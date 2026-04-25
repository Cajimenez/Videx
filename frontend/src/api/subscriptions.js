import apiClient from './client'

export const subscriptionApi = {
  getMy: () => apiClient.get('/subscription/my'),
  getById: (id) => apiClient.get(`/subscription/${id}`),
  create: (data) => apiClient.post('/subscription', data),
  initiate: (data) => apiClient.post('/subscription/initiate', data),
  confirmPayPal: (data) => apiClient.post('/subscription/paypal/confirm', data),
  getKushkiConfig: () => apiClient.get('/subscription/kushki-config'),
  cancel: (id) => apiClient.post(`/subscription/${id}/cancel`)
}
