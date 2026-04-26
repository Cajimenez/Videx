const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000'

/**
 * Convert a relative storage path like /uploads/logos/abc.jpg into
 * a full URL pointing at the API server so it loads correctly when
 * the frontend runs on a different origin (e.g. localhost:5173 vs :5000).
 */
export function getMediaUrl(path) {
  if (!path) return null
  if (path.startsWith('http://') || path.startsWith('https://')) return path
  // Ensure exactly one leading slash
  const normalised = path.startsWith('/') ? path : `/${path}`
  return `${API_BASE}${normalised}`
}
