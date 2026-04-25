import { defineStore } from 'pinia'
import { ref } from 'vue'
import { businessApi } from '@/api/businesses'

export const useBusinessStore = defineStore('business', () => {
  const businesses = ref([])
  const currentBusiness = ref(null)
  const myBusiness = ref(null)
  const loading = ref(false)
  const pagination = ref({ totalCount: 0, pageNumber: 1, pageSize: 12, totalPages: 0 })

  async function fetchAll(params = {}) {
    loading.value = true
    try {
      const { data } = await businessApi.getAll(params)
      businesses.value = data.items
      pagination.value = { totalCount: data.totalCount, pageNumber: data.pageNumber, pageSize: data.pageSize, totalPages: data.totalPages }
    } finally {
      loading.value = false
    }
  }

  async function fetchById(id) {
    const { data } = await businessApi.getById(id)
    currentBusiness.value = data
    return data
  }

  async function fetchMy() {
    try {
      const { data } = await businessApi.getMy()
      myBusiness.value = data
      return data
    } catch {
      myBusiness.value = null
      return null
    }
  }

  async function create(payload) {
    const { data } = await businessApi.create(payload)
    myBusiness.value = data
    return data
  }

  async function update(id, payload) {
    const { data } = await businessApi.update(id, payload)
    myBusiness.value = data
    return data
  }

  return { businesses, currentBusiness, myBusiness, loading, pagination, fetchAll, fetchById, fetchMy, create, update }
})
