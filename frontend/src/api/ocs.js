import apiClient from './client'

export const ocsApi = {
  /** Returns an array of segments for the given zone and UTC time range. */
  timeline: (zoneId, from, to) =>
    apiClient.get('/ocs/timeline', { params: { zoneId, from, to } }),

  /** Returns { url, offset, start, end } for the first segment covering `at`. */
  playback: (zoneId, at) =>
    apiClient.get('/ocs/playback', { params: { zoneId, at } }),
}
