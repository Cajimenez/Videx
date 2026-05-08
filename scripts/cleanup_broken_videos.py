"""
cleanup_broken_videos.py
------------------------
Lists all videos for a business, identifies ones that are broken
(empty storagePath, or storagePath that no longer exists in R2),
and deletes them from the Videx database.

A video is "broken" if:
  1. storagePath is empty / missing in the database
  2. storagePath is set but the object does not exist in R2

Runs as a dry run first — shows the list of broken videos and asks
for confirmation before deleting anything.

Requirements:
    pip install boto3 requests

Usage:
    python cleanup_broken_videos.py
    python cleanup_broken_videos.py --dry-run   (list only, no deletions)
    python cleanup_broken_videos.py --force     (delete without asking)
"""

import sys
import argparse
import requests
import boto3
from botocore.config import Config
from botocore.exceptions import ClientError

# ══════════════════════════════════════════════════════════════════════════════
#  CONFIGURATION — fill these in before running
# ══════════════════════════════════════════════════════════════════════════════

VIDEX_API_URL  = "https://videx-production.up.railway.app/api/v1"
VIDEX_EMAIL    = "YOUR_BUSINESS_OWNER_EMAIL"
VIDEX_PASSWORD = "YOUR_BUSINESS_OWNER_PASSWORD"
BUSINESS_ID    = "YOUR_BUSINESS_ID"   # e.g. "1BDB9200-67C6-48C5-AE56-FB8D13E29FA9"

R2_ACCOUNT_ID  = "44174ff16a9d79fb3e96c3dc78405cc8"
R2_ACCESS_KEY  = "809769baeb9bd8ebb54cb08aa332b4d7"
R2_SECRET_KEY  = "0d3cc8f342cd9927b272c769bbda98360be81ff028142756d61a44c74cd5ff0a"
R2_BUCKET      = "videx-media"

# ══════════════════════════════════════════════════════════════════════════════


def get_r2_client():
    return boto3.client(
        "s3",
        endpoint_url=f"https://{R2_ACCOUNT_ID}.r2.cloudflarestorage.com",
        aws_access_key_id=R2_ACCESS_KEY,
        aws_secret_access_key=R2_SECRET_KEY,
        config=Config(signature_version="s3v4"),
        region_name="auto",
    )


def r2_key_exists(r2, key):
    """Returns True if the key exists in R2, False otherwise."""
    try:
        r2.head_object(Bucket=R2_BUCKET, Key=key)
        return True
    except ClientError as e:
        if e.response["Error"]["Code"] in ("404", "NoSuchKey"):
            return False
        raise  # unexpected error — re-raise


def get_token():
    resp = requests.post(f"{VIDEX_API_URL}/auth/login", json={
        "email":    VIDEX_EMAIL,
        "password": VIDEX_PASSWORD,
    }, timeout=15)
    resp.raise_for_status()
    return resp.json()["token"]


def list_videos(token):
    """Returns all videos for BUSINESS_ID (all pages)."""
    videos = []
    page = 1
    while True:
        resp = requests.get(
            f"{VIDEX_API_URL}/video/business/{BUSINESS_ID}",
            headers={"Authorization": f"Bearer {token}"},
            timeout=15,
        )
        resp.raise_for_status()
        data = resp.json()
        # GetByBusiness returns a plain list (not paged)
        if isinstance(data, list):
            videos = data
            break
        # If it ever becomes paged:
        items = data.get("items", data.get("data", []))
        videos.extend(items)
        total = data.get("totalCount", len(videos))
        if len(videos) >= total:
            break
        page += 1
    return videos


def delete_video(token, video_id):
    resp = requests.delete(
        f"{VIDEX_API_URL}/video/{video_id}",
        headers={"Authorization": f"Bearer {token}"},
        timeout=15,
    )
    return resp.status_code == 204


def main():
    parser = argparse.ArgumentParser(description="Remove broken video records from Videx")
    parser.add_argument("--dry-run", action="store_true",
                        help="List broken videos without deleting")
    parser.add_argument("--force", action="store_true",
                        help="Delete without asking for confirmation")
    args = parser.parse_args()

    print("Authenticating with Videx API...")
    token = get_token()
    print("✓ Authenticated\n")

    print(f"Fetching videos for business {BUSINESS_ID}...")
    videos = list_videos(token)
    print(f"✓ Found {len(videos)} video(s)\n")

    if not videos:
        print("Nothing to check.")
        return

    print("Connecting to R2...")
    r2 = get_r2_client()
    print("✓ Connected to R2\n")

    broken = []
    ok = []

    print(f"{'ID':<38}  {'Status':<22}  StoragePath")
    print("-" * 100)

    for v in videos:
        vid_id      = v.get("id", "")
        file_name   = v.get("fileName", "")
        storage_path = v.get("storagePath", "") or ""

        if not storage_path.strip():
            reason = "EMPTY storagePath"
            broken.append((vid_id, file_name, storage_path, reason))
            print(f"{vid_id}  {reason:<22}  (none)")
            continue

        # Check the key actually exists in R2
        exists = r2_key_exists(r2, storage_path)
        if exists:
            ok.append(vid_id)
            print(f"{vid_id}  {'OK':<22}  {storage_path}")
        else:
            reason = "NOT FOUND in R2"
            broken.append((vid_id, file_name, storage_path, reason))
            print(f"{vid_id}  {reason:<22}  {storage_path}")

    print()
    print(f"Summary: {len(ok)} OK, {len(broken)} broken")

    if not broken:
        print("No broken videos found — nothing to do.")
        return

    print("\nBroken videos:")
    for vid_id, file_name, sp, reason in broken:
        print(f"  [{reason}] {file_name or '(no filename)'}  ({vid_id})")
        if sp:
            print(f"           R2 key: {sp}")

    if args.dry_run:
        print("\n[DRY RUN] No changes made.")
        return

    if not args.force:
        answer = input(f"\nDelete these {len(broken)} broken video record(s)? (yes/no): ")
        if answer.strip().lower() != "yes":
            print("Aborted.")
            return

    print("\nDeleting broken records...")
    deleted = 0
    failed = 0
    for vid_id, file_name, sp, reason in broken:
        ok_del = delete_video(token, vid_id)
        if ok_del:
            print(f"  ✓ Deleted {file_name or vid_id}")
            deleted += 1
        else:
            print(f"  ✗ Failed to delete {file_name or vid_id} ({vid_id})")
            failed += 1

    print(f"\nDone: {deleted} deleted, {failed} failed.")


if __name__ == "__main__":
    main()
