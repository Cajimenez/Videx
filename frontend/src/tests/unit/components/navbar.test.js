import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import NavbarComponent from '@/components/layout/NavbarComponent.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('vue-router', () => ({
  useRouter: () => ({ push: vi.fn() }),
  useRoute: () => ({ query: {}, params: {} }),
  RouterLink: { template: '<a><slot /></a>' },
  RouterView: { template: '<div />' },
}))

function makeI18n(locale = 'en') {
  return createI18n({ legacy: false, locale, fallbackLocale: 'en', messages: { en, es } })
}

function mountNavbar(authState = {}, locale = 'en') {
  const i18n = makeI18n(locale)
  return mount(NavbarComponent, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: { auth: authState },
          stubActions: true,
        }),
        i18n,
      ],
      stubs: {
        RouterLink: { template: '<a><slot /></a>' },
        RouterView: { template: '<div />' },
      },
    },
  })
}

describe('NavbarComponent', () => {
  it('shows Login and Get Started when logged out', () => {
    const wrapper = mountNavbar({ token: null, user: null })
    expect(wrapper.text()).toContain('Login')
    expect(wrapper.text()).toContain('Get Started')
  })

  it('shows Dashboard link when user is BusinessOwner', () => {
    const wrapper = mountNavbar({
      token: 'fake-token',
      user: { firstName: 'John', lastName: 'Doe', role: 'BusinessOwner' },
    })
    expect(wrapper.text()).toContain('Dashboard')
  })

  it('hides Dashboard link when user is Client', () => {
    const wrapper = mountNavbar({
      token: 'fake-token',
      user: { firstName: 'Jane', lastName: 'Doe', role: 'Client' },
    })
    expect(wrapper.text()).not.toContain('Dashboard')
  })

  it('shows user initials and first name in dropdown when logged in', () => {
    const wrapper = mountNavbar({
      token: 'fake-token',
      user: { firstName: 'Alice', lastName: 'Smith', role: 'Client' },
    })
    expect(wrapper.text()).toContain('AS')
    expect(wrapper.text()).toContain('Alice')
  })

  it('toggleLocale switches from en to es and persists to localStorage', async () => {
    const setItemSpy = vi.spyOn(Storage.prototype, 'setItem')
    const wrapper = mountNavbar({ token: null, user: null }, 'en')
    // Locale button should show "ES" when current is 'en'
    const btn = wrapper.find('button.btn-outline-light')
    expect(btn.text()).toBe('ES')
    await btn.trigger('click')
    expect(btn.text()).toBe('EN')
    expect(setItemSpy).toHaveBeenCalledWith('videx-locale', 'es')
    setItemSpy.mockRestore()
  })

  it('toggleLocale switches from es to en', async () => {
    // Start at 'en', toggle to 'es' first
    const wrapper = mountNavbar({ token: null, user: null }, 'en')
    const btn = wrapper.find('button.btn-outline-light')
    // First click: en -> es
    await btn.trigger('click')
    expect(btn.text()).toBe('EN') // when locale is 'es', btn shows 'EN'

    // Second click: es -> en
    await btn.trigger('click')
    expect(btn.text()).toBe('ES') // when locale is 'en', btn shows 'ES'

    // Verify localStorage was set with 'en' (it was set twice: first 'es', then 'en')
    expect(localStorage.getItem('videx-locale')).toBe('en')
  })

  it('language button shows EN when locale is es', () => {
    const wrapper = mountNavbar({ token: null, user: null }, 'es')
    expect(wrapper.find('button.btn-outline-light').text()).toBe('EN')
  })

  it('language button shows ES when locale is en', () => {
    const wrapper = mountNavbar({ token: null, user: null }, 'en')
    expect(wrapper.find('button.btn-outline-light').text()).toBe('ES')
  })
})
