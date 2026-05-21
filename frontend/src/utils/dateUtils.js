import dayjs from 'dayjs'
import relativeTime from 'dayjs/plugin/relativeTime'

// Register once here so every consumer of fromNow() works regardless of which
// components have been mounted (dayjs plugins are global, idempotent to re-extend).
dayjs.extend(relativeTime)

/**
 * Ensures a date string from the API (which is always UTC but may lack the
 * 'Z' suffix due to EF Core returning DateTimeKind.Unspecified) is treated
 * as UTC before converting to the browser's local timezone.
 *
 * Without this, dayjs would interpret the bare ISO string as local time and
 * display the UTC value unchanged — e.g. "06:09" instead of "00:09" in UTC-6.
 */
function toUtc(date) {
  if (!date) return null
  const s = String(date)
  // Already has timezone info — leave it alone
  if (s.endsWith('Z') || /[+-]\d{2}:\d{2}$/.test(s)) return s
  // Bare ISO string → treat as UTC
  return s + 'Z'
}

/**
 * Formats a date as "May 2, 2026 00:09" in the browser's local timezone.
 */
export function formatDateTime(date) {
  return dayjs(toUtc(date)).format('MMM D, YYYY HH:mm')
}

/**
 * Formats a date as "May 2, 2026" (date only) in the browser's local timezone.
 */
export function formatDate(date) {
  return dayjs(toUtc(date)).format('MMM D, YYYY')
}

/**
 * Returns a relative time string like "3 hours ago".
 */
export function fromNow(date) {
  return dayjs(toUtc(date)).fromNow()
}
