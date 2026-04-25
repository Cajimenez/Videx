import { defineStore } from 'pinia'
import { ref } from 'vue'
import { videoApi } from '@/api/videos'

export const useVideoStore = defineStore('video', () => {
  const videos = ref([])
  const currentVideo = ref(null)
  const loading = ref(false)
  const pagination = ref({ totalCount: 0, pageNumber: 1, pageSize: 12, totalPages: 0 })

  async function fetchFiltered(params = {}) {
    loading.value = true
    try {
      const { data } = await videoApi.getFiltered(params)
      videos.value = data.items
      pagination.value = data
    } finally {
      loading.value = false
    }
  }

  async function fetchById(id) {
    const { data } = await videoApi.getById(id)
    currentVideo.value = data
    return data
  }

  async function fetchByBusiness(businessId) {
    const { data } = await videoApi.getByBusiness(businessId)
    videos.value = data
    return data
  }

  async function upload(formData) {
    const { data } = await videoApi.upload(formData)
    return data
  }

  async function remove(id) {
    await videoApi.delete(id)
    videos.value = videos.value.filter(v => v.id !== id)
  }

  return { videos, currentVideo, loading, pagination, fetchFiltered, fetchById, fetchByBusiness, upload, remove }
})
