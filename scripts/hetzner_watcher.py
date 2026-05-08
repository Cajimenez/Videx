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
import re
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

# The business, location and zone these videos belong to
# Get the IDs from the Videx dashboard URL or API responses.
BUSINESS_ID     = "YOUR_BUSINESS_ID"       # e.g. "61a37304-d824-4eb8-b335-30415be6794b"
LOCATION_ID     = "YOUR_LOCATION_ID"       # e.g. "abc12345-..." — set to None if no specific location
                                            # LOCATION_ID = None
ZONE_ID         = "YOUR_ZONE_ID"           # e.g. "d7e8f901-..." — the camera zone (required if location set)
                                            # ZONE_ID = None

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
        "zoneId":         ZONE_ID,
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


def parse_recorded_at(file_name, local_path):
    """
    Tries to extract a timezone-aware datetime from the filename stem.

    Cameras typically name files like:
        cam1 2026-05-02 00:09:31.934255-06:00.mp4
        cam1_2026-05-02T00:09:31+00:00.mp4

    Falls back to the file's mtime (UTC) if no datetime is found.
    The returned value is always UTC-aware so isoformat() produces a
    correct ISO-8601 string (e.g. "2026-05-02T00:09:31.934255-06:00").
    """
    stem = Path(file_name).stem
    # Match: YYYY-MM-DD (space or T) HH:MM:SS  optional .fraction  optional ±HH:MM or Z
    pattern = r'(\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:[+-]\d{2}:\d{2}|Z)?)'
    m = re.search(pattern, stem)
    if m:
        dt_str = m.group(1).replace(' ', 'T')  # normalise separator
        dt_str = dt_str.replace('Z', '+00:00')  # fromisoformat doesn't accept Z on 3.10-
        try:
            return datetime.fromisoformat(dt_str)
        except ValueError:
            pass

    # Fallback: file modification time in UTC
    return datetime.fromtimestamp(os.path.getmtime(local_path), tz=timezone.utc)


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
    recorded_at = parse_recorded_at(file_name, local_path)
    log.info(f"  RecordedAt: {recorded_at.isoformat()}")
    register_video(r2_key, file_name, file_size, recorded_at, content_type)


# ── Already-uploaded tracking ─────────────────────────────────────────────────
# Keeps track of local paths already processed in this session to avoid
# processing a file twice (once during scan, once when watchdog fires).

_processed = set()


def already_processed(local_path):
    return local_path in _processed


def mark_processed(local_path):
    _processed.add(local_path)


# ── Scan existing files ───────────────────────────────────────────────────────

def scan_existing():
    """
    Walks WATCH_PATH and uploads every video file that is not yet in R2.
    Skips files that are still being written (size still changing).
    """
    log.info("=== Scanning existing files ===")
    r2 = get_r2_client()

    found = []
    for root, _, files in os.walk(WATCH_PATH):
        for fname in files:
            ext = Path(fname).suffix.lower()
            if ext in VIDEO_EXTENSIONS:
                found.append(os.path.join(root, fname))

    if not found:
        log.info("  No existing video files found.\n")
        return

    log.info(f"  Found {len(found)} video file(s). Checking which are missing from R2...")

    skipped = 0
    uploaded = 0
    failed = 0

    for local_path in found:
        file_name = os.path.basename(local_path)

        # Build a deterministic R2 key based on the relative path so we can
        # check existence without storing a separate state file.
        # Sanitize each segment so the key (and resulting public URL) has no
        # spaces, colons or other URL-unsafe characters.
        rel = os.path.relpath(local_path, WATCH_PATH).replace("\\", "/")
        safe_rel = "/".join(
            re.sub(r"[^\w.\-]", "_", seg) for seg in rel.split("/")
        )
        r2_key = f"{R2_FOLDER}/existing/{safe_rel}"

        try:
            r2.head_object(Bucket=R2_BUCKET, Key=r2_key)
            log.info(f"  [skip] {file_name} — already in R2")
            mark_processed(local_path)
            skipped += 1
            continue
        except Exception:
            pass  # not in R2 yet → upload it

        log.info(f"  [upload] {file_name}")

        # Make sure file is not still being written
        if not is_file_stable(local_path):
            log.warning(f"  File still being written, skipping: {file_name}")
            failed += 1
            continue

        file_size = os.path.getsize(local_path)
        ext = Path(file_name).suffix.lower()
        content_type = "video/mp4" if ext == ".mp4" else "video/x-matroska"

        try:
            with open(local_path, "rb") as f:
                r2.put_object(
                    Bucket=R2_BUCKET,
                    Key=r2_key,
                    Body=f,
                    ContentType=content_type,
                )
            log.info(f"  ✓ Uploaded to R2: {r2_key}")
        except Exception as e:
            log.error(f"  ✗ R2 upload failed for {file_name}: {e}")
            failed += 1
            continue

        recorded_at = parse_recorded_at(file_name, local_path)
        log.info(f"  RecordedAt: {recorded_at.isoformat()}")
        register_video(r2_key, file_name, file_size, recorded_at, content_type)
        mark_processed(local_path)
        uploaded += 1

    log.info(f"=== Scan complete: {uploaded} uploaded, {skipped} skipped, {failed} failed ===\n")


# ── Watchdog handler ──────────────────────────────────────────────────────────

class VideoHandler(FileSystemEventHandler):
    def on_created(self, event):
        if not event.is_directory and not already_processed(event.src_path):
            process_file(event.src_path)

    def on_moved(self, event):
        # Some cameras write to a temp file then rename it
        if not event.is_directory and not already_processed(event.dest_path):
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
    log.info(f"  Zone:     {ZONE_ID or 'None'}")
    log.info(f"  R2 bucket: {R2_BUCKET} / {R2_FOLDER}")
    log.info("")

    # Step 1 — process files already on disk before we start watching
    scan_existing()

    # Step 2 — keep watching for new files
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
