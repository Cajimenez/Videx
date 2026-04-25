import apiClient from './client'

export const locationApi = {
  getByBusiness: (businessId) => apiClient.get(`/businesses/${businessId}/locations`),
  create: (businessId, data) => apiClient.post(`/businesses/${businessId}/locations`, data),
  update: (businessId, id, data) => apiClient.put(`/businesses/${businessId}/locations/${id}`, data),
  delete: (businessId, id) => apiClient.delete(`/businesses/${businessId}/locations/${id}`)
}
