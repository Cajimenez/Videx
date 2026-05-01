"""
hetzner_watcher.py
------------------
Watches a local directory for new video files, uploads them to Cloudflare R2,
and registers them in the Videx API so they appear in the dashboard.

Files are NEVER deleted from the local server.

Requirements:
    pip install watchdog boto3 requests

Usage:
    python hetzner_watcher.py
"""

import os
import time
import logging
import requests
import boto3
from botocore.config import Config
from pathlib import Path
from datetime import datetime, timezone
from watchdog.observers import Observer
from watchdog.events import FileSystemEventHandler

# ══════════════════════════════════════════════════════════════════════════════
#  CONFIGURATION — edit these values before running
# ══════════════════════════════════════════════════════════════════════════════

# Path to the folder on this server where the cameras save videos
WATCH_PATH = "/recordings"

# Video file extensions to process
VIDEO_EXTENSIONS = {".mp4", ".mkv", ".avi", ".mov", ".ts"}

# How many seconds to wait after a file stops growing before uploading
# (ensures the camera finished writing the file)
STABLE_WAIT_SECONDS = 5

# ── Cloudflare R2 ─────────────────────────────────────────────────────────────
R2_ACCOUNT_ID   = "44174ff16a9d79fb3e96c3dc78405cc8"
R2_ACCESS_KEY   = "809769baeb9bd8ebb54cb08aa332b4d7"
R2_SECRET_KEY   = "0d3cc8f342cd9927b272c769bbda98360be81ff028142756d61a44c74cd5ff0a"
R2_BUCKET       = "videx-media"
R2_PUBLIC_URL   = "https://pub-d1e7fa4e8e8241ecb390cf19841c5f1e.r2.dev"

# ── Videx API ─────────────────────────────────────────────────────────────────
VIDEX_API_URL   = "https://videx-production.up.railway.app/api/v1"

# Credentials of the BusinessOwner account that owns the videos
VIDEX_EMAIL     = "YOUR_BUSINESS_OWNER_EMAIL"
VIDEX_PASSWORD  = "YOUR_BUSINESS_OWNER_PASSWORD"

# The business and location these videos belong to (get the IDs from the Videx dashboard URL)
BUSINESS_ID     = "YOUR_BUSINESS_ID"       # e.g. "61a37304-d824-4eb8-b335-30415be6794b"
LOCATION_ID     = "YOUR_LOCATION_ID"       # e.g. "abc12345-..." — set to None if no specific location
                                            # LOCATION_ID = None

# R2 folder where videos will be stored (no trailing slash)
R2_FOLDER       = f"videos/{BUSINESS_ID}"

# ══════════════════════════════════════════════════════════════════════════════

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
    handlers=[
        logging.StreamHandler(),
        logging.FileHandler("watcher.log"),
    ]
)
log = logging.getLogger("videx-watcher")


# ── R2 client ────────────────────────────────────────────────────────────────

def get_r2_client():
    return boto3.client(
        "s3",
        endpoint_url=f"https://{R2_ACCOUNT_ID}.r2.cloudflarestorage.com",
        aws_access_key_id=R2_ACCESS_KEY,
        aws_secret_access_key=R2_SECRET_KEY,
        config=Config(signature_version="s3v4"),
        region_name="auto",
    )


# ── Videx API auth ────────────────────────────────────────────────────────────

_token = None
_token_expiry = 0

def get_token():
    global _token, _token_expiry
    if _token and time.time() < _token_expiry:
        return _token

    log.info("Authenticating with Videx API...")
    resp = requests.post(f"{VIDEX_API_URL}/auth/login", json={
        "email": VIDEX_EMAIL,
        "password": VIDEX_PASSWORD,
    }, timeout=15)
    resp.raise_for_status()
    data = resp.json()
    _token = data["token"]
    _token_expiry = time.time() + 50 * 60  # refresh 10 min before expiry (60 min tokens)
    log.info("Authenticated successfully.")
    return _token


def register_video(storage_path, file_name, file_size, recorded_at, content_type="video/mp4"):
    token = get_token()
    title = Path(file_name).stem.replace("_", " ").replace("-", " ")

    payload = {
        "businessId":     BUSINESS_ID,
        "storeLocationId": LOCATION_ID,
        "storagePath":    storage_path,
        "fileName":       file_name,
        "title":          title,
        "description":    None,
        "recordedAt":     recorded_at.isoformat(),
        "contentType":    content_type,
        "fileSizeBytes":  file_size,
        "durationSeconds": 0,
    }

    resp = requests.post(
        f"{VIDEX_API_URL}/video/register",
        json=payload,
        headers={"Authorization": f"Bearer {token}"},
        timeout=15,
    )

    if resp.status_code == 201:
        video_id = resp.json().get("id")
        log.info(f"  ✓ Registered in Videx (id: {video_id})")
        return True
    elif resp.status_code == 400 and "already exists" in resp.text:
        log.info(f"  ⚠ Already registered in Videx, skipping.")
        return True
    else:
        log.error(f"  ✗ Failed to register in Videx: {resp.status_code} {resp.text}")
        return False


# ── Upload pipeline ────────────────────────────────────────────────────────────

def is_file_stable(path):
    """Returns True if the file hasn't changed size in STABLE_WAIT_SECONDS."""
    try:
        size1 = os.path.getsize(path)
        time.sleep(STABLE_WAIT_SECONDS)
        size2 = os.path.getsize(path)
        return size1 == size2 and size1 > 0
    except OSError:
        return False


def process_file(local_path):
    file_name = os.path.basename(local_path)
    ext = Path(file_name).suffix.lower()

    if ext not in VIDEO_EXTENSIONS:
        return

    log.info(f"New video detected: {local_path}")

    # Wait for camera to finish writing
    log.info("  Waiting for file to stabilize...")
    if not is_file_stable(local_path):
        log.warning("  File not stable yet, skipping (will retry on next event).")
        return

    file_size = os.path.getsize(local_path)
    size_mb = file_size / (1024 * 1024)
    log.info(f"  Size: {size_mb:.1f} MB")

    # Build R2 key
    import uuid
    r2_key = f"{R2_FOLDER}/{uuid.uuid4()}{ext}"

    # Upload to R2
    log.info(f"  Uploading to R2: {r2_key}")
    try:
        r2 = get_r2_client()
        content_type = "video/mp4" if ext == ".mp4" else "video/x-matroska"
        with open(local_path, "rb") as f:
            r2.put_object(
                Bucket=R2_BUCKET,
                Key=r2_key,
                Body=f,
                ContentType=content_type,
            )
        log.info(f"  ✓ Uploaded to R2 successfully")
    except Exception as e:
        log.error(f"  ✗ R2 upload failed: {e}")
        return

    # Register in Videx API
    log.info("  Registering in Videx...")
    recorded_at = datetime.fromtimestamp(os.path.getmtime(local_path), tz=timezone.utc)
    register_video(r2_key, file_name, file_size, recorded_at, content_type)


# ── Watchdog handler ──────────────────────────────────────────────────────────

class VideoHandler(FileSystemEventHandler):
    def on_created(self, event):
        if not event.is_directory:
            process_file(event.src_path)

    def on_moved(self, event):
        # Some cameras write to a temp file then rename it
        if not event.is_directory:
            process_file(event.dest_path)


# ── Entry point ───────────────────────────────────────────────────────────────

def main():
    if not os.path.isdir(WATCH_PATH):
        log.error(f"WATCH_PATH does not exist: {WATCH_PATH}")
        return

    log.info(f"Starting Videx watcher")
    log.info(f"  Watching: {WATCH_PATH}")
    log.info(f"  Business: {BUSINESS_ID}")
    log.info(f"  Location: {LOCATION_ID or 'None'}")
    log.info(f"  R2 bucket: {R2_BUCKET} / {R2_FOLDER}")

    observer = Observer()
    observer.schedule(VideoHandler(), WATCH_PATH, recursive=True)
    observer.start()

    log.info("Watcher running. Press Ctrl+C to stop.\n")
    try:
        while True:
            time.sleep(1)
    except KeyboardInterrupt:
        observer.stop()
        log.info("Watcher stopped.")
    observer.join()


if __name__ == "__main__":
    main()
