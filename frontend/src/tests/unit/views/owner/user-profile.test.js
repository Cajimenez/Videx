import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import UserProfileView from '@/views/owner/UserProfileView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/userProfile', () => ({
  userProfileApi: {
    update: vi.fn(),
  }
}))

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountView(user = { id: 'u1', firstName: 'John', lastName: 'Doe', email: 'john@test.com', role: 'BusinessOwner' }) {
  return mount(UserProfileView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: { auth: { token: 'tok', user } },
          stubActions: false,
        }),
        makeI18n(),
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('UserProfileView', () => {
  beforeEach(() => vi.clearAllMocks())

  it('renders user initials and email', async () => {
    const wrapper = mountView()
    await flushPromises()
    expect(wrapper.text()).toContain('JD')
    expect(wrapper.text()).toContain('john@test.com')
  })

  it('pre-fills form with user name', async () => {
    const wrapper = mountView()
    await flushPromises()
    const inputs = wrapper.findAll('input[type="text"]')
    expect(inputs[0].element.value).toBe('John')
    expect(inputs[1].element.value).toBe('Doe')
  })

  it('calls userProfileApi.update on submit', async () => {
    const { userProfileApi } = await import('@/api/userProfile')
    userProfileApi.update.mockResolvedValue({
      data: { userId: 'u1', email: 'john@test.com', firstName: 'Jane', lastName: 'Doe', role: 'BusinessOwner' }
    })

    const wrapper = mountView()
    await flushPromises()

    const [firstNameInput] = wrapper.findAll('input[type="text"]')
    await firstNameInput.setValue('Jane')

    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(userProfileApi.update).toHaveBeenCalledWith(
      expect.objectContaining({ firstName: 'Jane' })
    )
  })

  it('shows success message after save', async () => {
    const { userProfileApi } = await import('@/api/userProfile')
    userProfileApi.update.mockResolvedValue({
      data: { userId: 'u1', email: 'john@test.com', firstName: 'John', lastName: 'Doe', role: 'BusinessOwner' }
    })

    const wrapper = mountView()
    await flushPromises()
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('.alert-success').exists()).toBe(true)
  })

  it('shows error message on API failure', async () => {
    const { userProfileApi } = await import('@/api/userProfile')
    userProfileApi.update.mockRejectedValue({
      response: { data: { error: 'Current password is incorrect.' } }
    })

    const wrapper = mountView()
    await flushPromises()
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('.alert-danger').exists()).toBe(true)
    expect(wrapper.text()).toContain('Current password is incorrect.')
  })
})
