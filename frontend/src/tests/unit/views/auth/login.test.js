import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import LoginView from '@/views/auth/LoginView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

const mockPush = vi.fn()

vi.mock('vue-router', () => ({
  useRouter: () => ({ push: mockPush }),
  useRoute: () => ({ query: {}, params: {} }),
  RouterLink: { template: '<a><slot /></a>' },
  RouterView: { template: '<div />' },
}))

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountLogin(loginMock) {
  const i18n = makeI18n()
  return mount(LoginView, {
    global: {
      plugins: [
        createTestingPinia({
          stubActions: false,
          createSpy: vi.fn,
        }),
        i18n,
      ],
      stubs: {
        RouterLink: { template: '<a><slot /></a>' },
      },
      mocks: {
        // will be replaced by store mock below
      },
    },
  })
}

describe('LoginView', () => {
  beforeEach(() => {
    mockPush.mockClear()
  })

  it('renders email and password fields', () => {
    const wrapper = mountLogin()
    expect(wrapper.find('input[type="email"]').exists()).toBe(true)
    expect(wrapper.find('input[type="password"]').exists()).toBe(true)
  })

  it('renders login button', () => {
    const wrapper = mountLogin()
    expect(wrapper.find('button[type="submit"]').exists()).toBe(true)
  })

  it('calls authStore.login with email and password on submit', async () => {
    const i18n = makeI18n()
    const loginSpy = vi.fn().mockResolvedValue({ role: 'Client' })
    const wrapper = mount(LoginView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: { auth: { token: null, user: null } },
            stubActions: false,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    // Override store action
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.login = loginSpy

    await wrapper.find('input[type="email"]').setValue('test@example.com')
    await wrapper.find('input[type="password"]').setValue('password123')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(loginSpy).toHaveBeenCalledWith({
      email: 'test@example.com',
      password: 'password123',
    })
  })

  it('shows error message on failed login', async () => {
    const i18n = makeI18n()
    const wrapper = mount(LoginView, {
      global: {
        plugins: [
          createTestingPinia({ stubActions: false }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.login = vi.fn().mockRejectedValue({
      response: { data: { error: 'Invalid credentials' } }
    })

    await wrapper.find('input[type="email"]').setValue('bad@example.com')
    await wrapper.find('input[type="password"]').setValue('wrong')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.text()).toContain('Invalid credentials')
  })

  it('redirects to / on successful login as Client', async () => {
    const i18n = makeI18n()
    const wrapper = mount(LoginView, {
      global: {
        plugins: [
          createTestingPinia({ stubActions: false }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.login = vi.fn().mockResolvedValue({ role: 'Client' })

    await wrapper.find('input[type="email"]').setValue('test@example.com')
    await wrapper.find('input[type="password"]').setValue('pass')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(mockPush).toHaveBeenCalledWith('/videos')
  })

  it('login button is disabled while loading', async () => {
    const i18n = makeI18n()
    let resolveLogin
    const wrapper = mount(LoginView, {
      global: {
        plugins: [
          createTestingPinia({ stubActions: false }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.login = vi.fn().mockReturnValue(new Promise(r => { resolveLogin = r }))

    await wrapper.find('input[type="email"]').setValue('test@example.com')
    await wrapper.find('input[type="password"]').setValue('pass')
    await wrapper.find('form').trigger('submit')
    // Don't flush yet — while loading the button should be disabled
    await new Promise(r => setTimeout(r, 0))
    expect(wrapper.find('button[type="submit"]').attributes('disabled')).toBeDefined()
    resolveLogin({ role: 'Client' })
    await flushPromises()
  })
})
