import apiClient from './client'

export const businessApi = {
  getAll: (params) => apiClient.get('/business', { params }),
  getById: (id) => apiClient.get(`/business/${id}`),
  getMy: () => apiClient.get('/business/my'),
  create: (data) => apiClient.post('/business', data),
  update: (id, data) => apiClient.put(`/business/${id}`, data),
  delete: (id) => apiClient.delete(`/business/${id}`),
  uploadLogo: (id, file) => {
    const form = new FormData()
    form.append('file', file)
    return apiClient.post(`/business/${id}/logo`, form, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
  }
}
