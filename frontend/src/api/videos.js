import apiClient from './client'

// Build the video proxy stream URL using the same base URL that axios uses.
// This avoids relying on Request.Host in the API (which may return an internal
// hostname when the server runs behind Railway's reverse proxy).
const streamProxyUrl = (id) => {
  const base = (apiClient.defaults.baseURL || '').replace(/\/+$/, '')
  return `${base}/video/${id}/stream`
}

export const videoApi = {
  getFiltered: (params) => apiClient.get('/video', { params }),
  getById: (id) => apiClient.get(`/video/${id}`),
  getByBusiness: (businessId) => apiClient.get(`/video/business/${businessId}`),
  // Returns the direct proxy URL — no network round-trip needed
  getStreamUrl: (id) => Promise.resolve({ data: { url: streamProxyUrl(id) } }),
  // Also exposed for components that need the raw URL
  streamProxyUrl,
  upload: (formData) => apiClient.post('/video/upload', formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  }),
  update: (id, data) => apiClient.put(`/video/${id}`, data),
  delete: (id) => apiClient.delete(`/video/${id}`),
  deleteAllByBusiness: (businessId) => apiClient.delete(`/video/business/${businessId}/all`),
  getSessions: (params) => apiClient.get('/video/sessions', { params })
}
