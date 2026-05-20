/**
 * borrar-videos — Cloudflare Worker
 *
 * Deletes all objects under the "videos/" prefix of the R2 bucket
 * that were uploaded more than 2 weeks ago.
 *
 * Runs automatically every day at 03:00 UTC via cron trigger.
 * Can also be triggered manually: GET /?secret=<TRIGGER_SECRET>
 *
 * Required bindings (wrangler.toml):
 *   BUCKET  — R2 bucket "videx-media"
 *
 * Optional secret (set via `wrangler secret put TRIGGER_SECRET`):
 *   TRIGGER_SECRET  — any string; protects the manual HTTP trigger
 */

const TWO_WEEKS_MS = 14 * 24 * 60 * 60 * 1000;
const VIDEO_PREFIX = 'videos/';

/**
 * Lists every object under VIDEO_PREFIX, deletes those older than 2 weeks,
 * and returns a summary { deleted, kept, errors }.
 */
async function runCleanup(bucket) {
  const cutoff = new Date(Date.now() - TWO_WEEKS_MS);
  let deleted = 0;
  let kept    = 0;
  let errors  = 0;
  let cursor  = undefined;

  console.log(`[borrar-videos] Starting cleanup. Cutoff: ${cutoff.toISOString()}`);

  do {
    // R2 list() returns up to 1 000 objects per call; paginate with cursor
    const listed = await bucket.list({
      prefix: VIDEO_PREFIX,
      cursor,
      limit: 1000,
    });

    const stale = listed.objects.filter(obj => obj.uploaded < cutoff);
    const fresh = listed.objects.length - stale.length;
    kept += fresh;

    if (stale.length > 0) {
      const keys = stale.map(obj => obj.key);
      try {
        // R2 delete() accepts a single key or an array of keys
        await bucket.delete(keys);
        deleted += keys.length;
        console.log(`[borrar-videos] Deleted ${keys.length} objects: ${keys.slice(0, 5).join(', ')}${keys.length > 5 ? '…' : ''}`);
      } catch (err) {
        errors += keys.length;
        console.error(`[borrar-videos] Batch delete failed:`, err.message);
      }
    }

    cursor = listed.truncated ? listed.cursor : undefined;
  } while (cursor);

  const summary = { deleted, kept, errors, cutoff: cutoff.toISOString() };
  console.log(`[borrar-videos] Done.`, summary);
  return summary;
}

export default {
  // ── Cron trigger (runs daily at 03:00 UTC) ─────────────────────────────────
  async scheduled(_event, env, _ctx) {
    await runCleanup(env.BUCKET);
  },

  // ── Manual HTTP trigger (for testing / on-demand runs) ────────────────────
  async fetch(request, env, _ctx) {
    const url    = new URL(request.url);
    const secret = url.searchParams.get('secret');

    // Reject if no secret is configured or the request secret doesn't match
    if (!env.TRIGGER_SECRET || secret !== env.TRIGGER_SECRET) {
      return new Response('Unauthorized', { status: 401 });
    }

    try {
      const summary = await runCleanup(env.BUCKET);
      return new Response(JSON.stringify(summary, null, 2), {
        headers: { 'Content-Type': 'application/json' },
      });
    } catch (err) {
      return new Response(JSON.stringify({ error: err.message }), {
        status: 500,
        headers: { 'Content-Type': 'application/json' },
      });
    }
  },
};
