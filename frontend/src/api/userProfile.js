import apiClient from './client'

export const userProfileApi = {
  get: () => apiClient.get('/user/profile'),
  update: (data) => apiClient.put('/user/profile', data),
  uploadPicture: (file) => {
    const fd = new FormData()
    fd.append('file', file)
    return apiClient.post('/user/profile/picture', fd, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
  }
}
