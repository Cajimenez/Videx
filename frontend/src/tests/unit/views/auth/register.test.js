import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import RegisterView from '@/views/auth/RegisterView.vue'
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

describe('RegisterView', () => {
  beforeEach(() => {
    mockPush.mockClear()
  })

  it('renders firstName, lastName, email, password fields', () => {
    const i18n = makeI18n()
    const wrapper = mount(RegisterView, {
      global: {
        plugins: [createTestingPinia({ stubActions: false }), i18n],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const inputs = wrapper.findAll('input')
    const types = inputs.map(i => i.attributes('type') || 'text')
    expect(types).toContain('text') // firstName, lastName
    expect(types).toContain('email')
    expect(types).toContain('password')
  })

  it('shows role selection cards (Client, BusinessOwner)', () => {
    const i18n = makeI18n()
    const wrapper = mount(RegisterView, {
      global: {
        plugins: [createTestingPinia({ stubActions: false }), i18n],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    expect(wrapper.text()).toContain('Business Owner')
    expect(wrapper.text()).toContain('Client')
  })

  it('selecting BusinessOwner role highlights it', async () => {
    const i18n = makeI18n()
    const wrapper = mount(RegisterView, {
      global: {
        plugins: [createTestingPinia({ stubActions: false }), i18n],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const roleDivs = wrapper.findAll('.flex-fill')
    // Find BusinessOwner card
    const ownerCard = roleDivs.find(d => d.text().includes('Business Owner'))
    await ownerCard.trigger('click')
    expect(ownerCard.classes()).toContain('border-primary')
  })

  it('calls authStore.register on submit', async () => {
    const i18n = makeI18n()
    const registerSpy = vi.fn().mockResolvedValue({ role: 'Client' })
    const wrapper = mount(RegisterView, {
      global: {
        plugins: [createTestingPinia({ stubActions: false }), i18n],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.register = registerSpy

    await wrapper.find('input[type="text"]').setValue('John')
    const lastNameInput = wrapper.findAll('input[type="text"]')[1]
    await lastNameInput.setValue('Doe')
    await wrapper.find('input[type="email"]').setValue('john@example.com')
    const pwdInputs = wrapper.findAll('input[type="password"]')
    await pwdInputs[0].setValue('Password1!')
    await pwdInputs[1].setValue('Password1!')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(registerSpy).toHaveBeenCalled()
  })

  it('shows error on registration failure', async () => {
    const i18n = makeI18n()
    const wrapper = mount(RegisterView, {
      global: {
        plugins: [createTestingPinia({ stubActions: false }), i18n],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    const { useAuthStore } = await import('@/stores/auth')
    const authStore = useAuthStore()
    authStore.register = vi.fn().mockRejectedValue({
      response: { data: { errors: ['Email already in use'] } }
    })

    await wrapper.find('input[type="text"]').setValue('John')
    await wrapper.find('input[type="email"]').setValue('john@example.com')
    const pwdInputs = wrapper.findAll('input[type="password"]')
    await pwdInputs[0].setValue('Password1!')
    await pwdInputs[1].setValue('Password1!')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.text()).toContain('Email already in use')
  })
})
