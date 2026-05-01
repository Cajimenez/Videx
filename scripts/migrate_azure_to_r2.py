"""
migrate_azure_to_r2.py
----------------------
Migrates video files for specific store locations from Azure Blob Storage to Cloudflare R2.
After running this script, update Storage:Provider = "R2" in Railway environment variables.

Requirements:
    pip install azure-storage-blob boto3 pyodbc

Usage:
    python migrate_azure_to_r2.py
    python migrate_azure_to_r2.py --location-ids "uuid1,uuid2"
    python migrate_azure_to_r2.py --all   (migrates all videos)
    python migrate_azure_to_r2.py --dry-run  (shows what would be migrated, no changes)
"""

import sys
import argparse
import pyodbc
import boto3
from botocore.config import Config
from azure.storage.blob import BlobServiceClient
from io import BytesIO

# ── Configuration ─────────────────────────────────────────────────────────────
# Fill these in before running. You can also set them as environment variables.

import os

SQL_SERVER   = os.getenv("SQL_SERVER",   "videx-sql-server.database.windows.net")
SQL_DATABASE = os.getenv("SQL_DATABASE", "VidexDb")
SQL_USER     = os.getenv("SQL_USER",     "videxadmin")
SQL_PASSWORD = os.getenv("SQL_PASSWORD", "YOUR_SQL_PASSWORD")

AZURE_CONN_STR  = os.getenv("AZURE_CONN_STR",  "YOUR_AZURE_BLOB_CONNECTION_STRING")
AZURE_CONTAINER = os.getenv("AZURE_CONTAINER", "videx-media")

R2_ACCOUNT_ID  = os.getenv("R2_ACCOUNT_ID",  "YOUR_R2_ACCOUNT_ID")
R2_ACCESS_KEY  = os.getenv("R2_ACCESS_KEY",  "YOUR_R2_ACCESS_KEY_ID")
R2_SECRET_KEY  = os.getenv("R2_SECRET_KEY",  "YOUR_R2_SECRET_ACCESS_KEY")
R2_BUCKET      = os.getenv("R2_BUCKET",      "videx-media")
R2_PUBLIC_URL  = os.getenv("R2_PUBLIC_URL",  "https://YOUR_PUBLIC_URL.r2.dev")

# ── Clients ───────────────────────────────────────────────────────────────────

def get_sql_connection():
    conn_str = (
        f"Driver={{ODBC Driver 18 for SQL Server}};"
        f"Server={SQL_SERVER};"
        f"Database={SQL_DATABASE};"
        f"UID={SQL_USER};"
        f"PWD={SQL_PASSWORD};"
        f"Encrypt=yes;TrustServerCertificate=no;Connection Timeout=30;"
    )
    return pyodbc.connect(conn_str)

def get_azure_container_client():
    service = BlobServiceClient.from_connection_string(AZURE_CONN_STR)
    return service.get_container_client(AZURE_CONTAINER)

def get_r2_client():
    return boto3.client(
        "s3",
        endpoint_url=f"https://{R2_ACCOUNT_ID}.r2.cloudflarestorage.com",
        aws_access_key_id=R2_ACCESS_KEY,
        aws_secret_access_key=R2_SECRET_KEY,
        config=Config(signature_version="s3v4"),
        region_name="auto",
    )

# ── Core logic ────────────────────────────────────────────────────────────────

def get_videos(cursor, location_ids=None):
    if location_ids:
        placeholders = ",".join(["?" for _ in location_ids])
        query = f"""
            SELECT v.Id, v.StoragePath, v.FileName, v.ContentType,
                   sl.Name AS LocationName, b.Name AS BusinessName
            FROM Videos v
            JOIN Businesses b ON b.Id = v.BusinessId
            LEFT JOIN StoreLocations sl ON sl.Id = v.StoreLocationId
            WHERE v.IsDeleted = 0
              AND v.StoreLocationId IN ({placeholders})
            ORDER BY b.Name, sl.Name
        """
        cursor.execute(query, location_ids)
    else:
        query = """
            SELECT v.Id, v.StoragePath, v.FileName, v.ContentType,
                   sl.Name AS LocationName, b.Name AS BusinessName
            FROM Videos v
            JOIN Businesses b ON b.Id = v.BusinessId
            LEFT JOIN StoreLocations sl ON sl.Id = v.StoreLocationId
            WHERE v.IsDeleted = 0
            ORDER BY b.Name, sl.Name
        """
        cursor.execute(query)

    return cursor.fetchall()

def file_exists_in_r2(r2, storage_path):
    try:
        r2.head_object(Bucket=R2_BUCKET, Key=storage_path)
        return True
    except Exception:
        return False

def migrate_video(azure_container, r2, video, dry_run=False):
    video_id, storage_path, file_name, content_type, location, business = video
    label = f"[{business} / {location or 'No location'}] {file_name}"

    print(f"  → {label}")
    print(f"    Path: {storage_path}")

    if dry_run:
        print(f"    [DRY RUN] Would copy to R2")
        return True

    # Check if already in R2
    if file_exists_in_r2(r2, storage_path):
        print(f"    ✓ Already exists in R2, skipping")
        return True

    try:
        # Download from Azure Blob
        blob_client = azure_container.get_blob_client(storage_path)
        data = BytesIO()
        blob_client.download_blob().readinto(data)
        data.seek(0)
        size_mb = data.getbuffer().nbytes / (1024 * 1024)
        print(f"    Downloaded {size_mb:.1f} MB from Azure")

        # Upload to R2
        r2.put_object(
            Bucket=R2_BUCKET,
            Key=storage_path,
            Body=data,
            ContentType=content_type or "video/mp4",
        )
        print(f"    ✓ Uploaded to R2 successfully")
        return True

    except Exception as e:
        print(f"    ✗ ERROR: {e}")
        return False

# ── Main ──────────────────────────────────────────────────────────────────────

def main():
    parser = argparse.ArgumentParser(description="Migrate videos from Azure Blob to Cloudflare R2")
    parser.add_argument("--location-ids", type=str, help="Comma-separated location UUIDs to migrate")
    parser.add_argument("--all", action="store_true", help="Migrate all videos")
    parser.add_argument("--dry-run", action="store_true", help="Show what would be migrated without making changes")
    args = parser.parse_args()

    if not args.all and not args.location_ids:
        print("Error: specify --all or --location-ids 'uuid1,uuid2'")
        print("Use --dry-run to preview without changes")
        sys.exit(1)

    location_ids = None
    if args.location_ids:
        location_ids = [lid.strip() for lid in args.location_ids.split(",")]

    dry_run = args.dry_run
    if dry_run:
        print("=== DRY RUN MODE — no changes will be made ===\n")

    print("Connecting to database...")
    conn = get_sql_connection()
    cursor = conn.cursor()

    print("Connecting to Azure Blob Storage...")
    azure_container = get_azure_container_client()

    print("Connecting to Cloudflare R2...")
    r2 = get_r2_client()

    print("\nFetching videos to migrate...")
    videos = get_videos(cursor, location_ids)
    print(f"Found {len(videos)} video(s) to migrate\n")

    if not videos:
        print("Nothing to migrate.")
        conn.close()
        return

    # Show summary first
    print("Videos to migrate:")
    for v in videos:
        vid_id, path, fname, ctype, loc, biz = v
        print(f"  - [{biz} / {loc or 'No location'}] {fname}")
    print()

    if not dry_run:
        confirm = input(f"Proceed with migrating {len(videos)} video(s)? (yes/no): ")
        if confirm.lower() != "yes":
            print("Aborted.")
            conn.close()
            return

    success, failed = 0, 0
    failed_videos = []

    print("\nMigrating...\n")
    for i, video in enumerate(videos, 1):
        print(f"[{i}/{len(videos)}]")
        ok = migrate_video(azure_container, r2, video, dry_run=dry_run)
        if ok:
            success += 1
        else:
            failed += 1
            failed_videos.append(video[2])  # filename

    conn.close()

    print(f"\n{'='*50}")
    if dry_run:
        print(f"DRY RUN complete. Would migrate {len(videos)} video(s).")
    else:
        print(f"Migration complete: {success} succeeded, {failed} failed")
        if failed_videos:
            print(f"Failed files: {', '.join(failed_videos)}")
        if failed == 0:
            print("\nNext step: In Railway, set Storage:Provider = R2")
            print("That will make the app serve videos from Cloudflare R2.")

if __name__ == "__main__":
    main()
