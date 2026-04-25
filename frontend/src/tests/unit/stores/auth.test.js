import { describe, it, expect, vi, beforeEach } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import { useAuthStore } from '@/stores/auth'

vi.mock('@/api/auth', () => ({
  authApi: {
    login: vi.fn(),
    register: vi.fn(),
    logout: vi.fn(),
  }
}))

import { authApi } from '@/api/auth'

describe('authStore', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    localStorage.clear()
  })

  it('isLoggedIn returns false when token is null', () => {
    const store = useAuthStore()
    store.token = null
    expect(store.isLoggedIn).toBe(false)
  })

  it('isLoggedIn returns true when token is set', () => {
    const store = useAuthStore()
    store.token = 'some-token'
    expect(store.isLoggedIn).toBe(true)
  })

  it('isBusinessOwner returns true only for BusinessOwner role', () => {
    const store = useAuthStore()
    store.user = { role: 'BusinessOwner' }
    expect(store.isBusinessOwner).toBe(true)
    store.user = { role: 'Client' }
    expect(store.isBusinessOwner).toBe(false)
  })

  it('isClient returns true only for Client role', () => {
    const store = useAuthStore()
    store.user = { role: 'Client' }
    expect(store.isClient).toBe(true)
    store.user = { role: 'BusinessOwner' }
    expect(store.isClient).toBe(false)
  })

  it('login action calls authApi.login and sets token/user', async () => {
    authApi.login.mockResolvedValue({
      data: {
        token: 'test-token',
        userId: 'user-1',
        email: 'test@example.com',
        firstName: 'Test',
        lastName: 'User',
        role: 'Client',
      }
    })

    const store = useAuthStore()
    const result = await store.login({ email: 'test@example.com', password: 'pass' })

    expect(authApi.login).toHaveBeenCalledWith({ email: 'test@example.com', password: 'pass' })
    expect(store.token).toBe('test-token')
    expect(store.user).toBeTruthy()
    expect(store.user.email).toBe('test@example.com')
    expect(result.token).toBe('test-token')
  })

  it('logout clears token and user', () => {
    const store = useAuthStore()
    store.token = 'some-token'
    store.user = { firstName: 'Alice' }
    store.logout()
    expect(store.token).toBeNull()
    expect(store.user).toBeNull()
    expect(localStorage.getItem('videx_token')).toBeNull()
    expect(localStorage.getItem('videx_user')).toBeNull()
  })

  it('register action calls authApi.register', async () => {
    authApi.register.mockResolvedValue({
      data: {
        token: 'reg-token',
        userId: 'user-2',
        email: 'new@example.com',
        firstName: 'New',
        lastName: 'User',
        role: 'BusinessOwner',
      }
    })

    const store = useAuthStore()
    const payload = { firstName: 'New', lastName: 'User', email: 'new@example.com', password: 'pass', role: 'BusinessOwner' }
    await store.register(payload)

    expect(authApi.register).toHaveBeenCalledWith(payload)
    expect(store.token).toBe('reg-token')
  })
})
