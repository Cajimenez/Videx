import apiClient from './client'

export const commentApi = {
  getByVideo: (videoId) => apiClient.get(`/comment/video/${videoId}`),
  create: (data) => apiClient.post('/comment', data),
  delete: (id) => apiClient.delete(`/comment/${id}`)
}
