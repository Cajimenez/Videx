import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { authApi } from '@/api/auth'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('videx_token') || null)
  const user = ref(JSON.parse(localStorage.getItem('videx_user') || 'null'))

  const isLoggedIn = computed(() => !!token.value)
  const isAdmin = computed(() => user.value?.role === 'Admin')
  const isBusinessOwner = computed(() => user.value?.role === 'BusinessOwner')
  const isClient = computed(() => user.value?.role === 'Client')

  function setAuth(authData) {
    if (authData.token) token.value = authData.token
    user.value = {
      id:                authData.userId,
      email:             authData.email,
      firstName:         authData.firstName,
      lastName:          authData.lastName,
      role:              authData.role,
      profilePictureUrl: authData.profilePictureUrl ?? user.value?.profilePictureUrl ?? null,
      notificationEmail: authData.notificationEmail  ?? user.value?.notificationEmail ?? null,
    }
    if (authData.token) localStorage.setItem('videx_token', authData.token)
    localStorage.setItem('videx_user', JSON.stringify(user.value))
  }

  async function login(credentials) {
    const { data } = await authApi.login(credentials)
    setAuth(data)
    return data
  }

  async function register(payload) {
    const { data } = await authApi.register(payload)
    setAuth(data)
    return data
  }

  function logout() {
    token.value = null
    user.value = null
    localStorage.removeItem('videx_token')
    localStorage.removeItem('videx_user')
  }

  return { token, user, isLoggedIn, isAdmin, isBusinessOwner, isClient, login, register, logout, setAuth }
})
