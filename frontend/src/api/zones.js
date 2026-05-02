import apiClient from './client'

export const zoneApi = {
  getByLocation: (locationId) => apiClient.get(`/locations/${locationId}/zones`),
  getById: (locationId, id) => apiClient.get(`/locations/${locationId}/zones/${id}`),
  create: (locationId, data) => apiClient.post(`/locations/${locationId}/zones`, data),
  update: (locationId, id, data) => apiClient.put(`/locations/${locationId}/zones/${id}`, data),
  delete: (locationId, id) => apiClient.delete(`/locations/${locationId}/zones/${id}`),
}
