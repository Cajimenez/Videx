import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import BusinessProfileView from '@/views/owner/BusinessProfileView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/businesses', () => ({
  businessApi: {
    getMy: vi.fn().mockResolvedValue({ data: null }),
    create: vi.fn(),
    update: vi.fn(),
    uploadLogo: vi.fn(),
    getAll: vi.fn().mockResolvedValue({ data: { items: [], totalCount: 0 } }),
    getById: vi.fn(),
  }
}))

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountProfile(myBusiness = null, stubActions = true) {
  const i18n = makeI18n()
  return mount(BusinessProfileView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            business: { myBusiness, loading: false },
          },
          stubActions,
        }),
        i18n,
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('BusinessProfileView', () => {
  it('shows No Business Yet + create button when no business and showForm=false', async () => {
    const wrapper = mountProfile(null)
    await flushPromises()
    expect(wrapper.text()).toContain('No Business Yet')
    expect(wrapper.find('button.btn-videx-primary').exists()).toBe(true)
  })

  it('shows form when create button is clicked (showForm=true)', async () => {
    const wrapper = mountProfile(null)
    await flushPromises()
    await wrapper.find('button.btn-videx-primary').trigger('click')
    expect(wrapper.find('form').exists()).toBe(true)
  })

  it('pre-fills form when myBusiness exists', async () => {
    const myBusiness = {
      id: '1',
      name: 'Test Business',
      description: 'A test',
      category: 'Restaurant',
      website: 'http://test.com',
      phone: '123456',
      email: 'biz@test.com',
    }
    const wrapper = mountProfile(myBusiness)
    await flushPromises()
    const nameInput = wrapper.find('input[type="text"]')
    expect(nameInput.element.value).toBe('Test Business')
  })

  it('calls bizStore.update on submit when business exists', async () => {
    const myBusiness = {
      id: '1',
      name: 'Existing Biz',
      description: '',
      category: 'Restaurant',
      website: '',
      phone: '',
      email: '',
    }
    const i18n = makeI18n()
    const wrapper = mount(BusinessProfileView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: { business: { myBusiness } },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    const { useBusinessStore } = await import('@/stores/business')
    const bizStore = useBusinessStore()
    bizStore.update = vi.fn().mockResolvedValue({ ...myBusiness })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(bizStore.update).toHaveBeenCalledWith('1', expect.any(Object))
  })

  it('calls bizStore.create on submit when no business', async () => {
    const i18n = makeI18n()
    const wrapper = mount(BusinessProfileView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: { business: { myBusiness: null } },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    // Click create button to show form
    await wrapper.find('button.btn-videx-primary').trigger('click')

    const { useBusinessStore } = await import('@/stores/business')
    const bizStore = useBusinessStore()
    bizStore.create = vi.fn().mockResolvedValue({ id: '2', name: 'New Biz', category: 'Other' })

    await wrapper.find('input[type="text"]').setValue('New Biz')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(bizStore.create).toHaveBeenCalled()
  })

  it('shows success message after save', async () => {
    const myBusiness = {
      id: '1',
      name: 'My Biz',
      description: '',
      category: 'Restaurant',
      website: '',
      phone: '',
      email: '',
    }
    const i18n = makeI18n()
    const wrapper = mount(BusinessProfileView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: { business: { myBusiness } },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    const { useBusinessStore } = await import('@/stores/business')
    const bizStore = useBusinessStore()
    bizStore.update = vi.fn().mockResolvedValue({ ...myBusiness })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.text()).toContain('Business profile saved successfully')
  })

  it('shows error message on failure', async () => {
    const myBusiness = {
      id: '1',
      name: 'My Biz',
      description: '',
      category: 'Restaurant',
      website: '',
      phone: '',
      email: '',
    }
    const i18n = makeI18n()
    const wrapper = mount(BusinessProfileView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: { business: { myBusiness } },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    const { useBusinessStore } = await import('@/stores/business')
    const bizStore = useBusinessStore()
    bizStore.update = vi.fn().mockRejectedValue({
      response: { data: { error: 'Server error' } }
    })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('.alert-danger').exists()).toBe(true)
    expect(wrapper.text()).toContain('Server error')
  })
})
