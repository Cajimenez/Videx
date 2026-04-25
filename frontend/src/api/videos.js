import apiClient from './client'

export const videoApi = {
  getFiltered: (params) => apiClient.get('/video', { params }),
  getById: (id) => apiClient.get(`/video/${id}`),
  getByBusiness: (businessId) => apiClient.get(`/video/business/${businessId}`),
  getStreamUrl: (id) => apiClient.get(`/video/${id}/stream-url`),
  upload: (formData) => apiClient.post('/video/upload', formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  }),
  update: (id, data) => apiClient.put(`/video/${id}`, data),
  delete: (id) => apiClient.delete(`/video/${id}`)
}
