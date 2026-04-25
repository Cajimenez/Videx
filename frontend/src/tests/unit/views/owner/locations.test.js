import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import LocationsView from '@/views/owner/LocationsView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/locations', () => ({
  locationApi: {
    getByBusiness: vi.fn().mockResolvedValue({ data: [] }),
    create: vi.fn().mockResolvedValue({ data: { id: '1', name: 'New Location', address: '123 St', city: 'NYC', country: 'US' } }),
    update: vi.fn().mockResolvedValue({ data: {} }),
    delete: vi.fn().mockResolvedValue({}),
  }
}))

import { locationApi } from '@/api/locations'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

const sampleLocations = [
  { id: 'loc-1', name: 'Main Branch', address: '123 Main St', city: 'New York', state: 'NY', country: 'US', postalCode: '10001' },
  { id: 'loc-2', name: 'Downtown', address: '456 City Ave', city: 'Boston', state: 'MA', country: 'US', postalCode: '02101' },
]

function mountLocations(myBusiness = null) {
  const i18n = makeI18n()
  return mount(LocationsView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: { business: { myBusiness, loading: false } },
          stubActions: true,
        }),
        i18n,
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('LocationsView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    locationApi.getByBusiness.mockResolvedValue({ data: [] })
  })

  it('shows warning when no business', async () => {
    const wrapper = mountLocations(null)
    await flushPromises()
    expect(wrapper.find('.alert-warning').exists()).toBe(true)
  })

  it('shows empty state when business exists but no locations', async () => {
    locationApi.getByBusiness.mockResolvedValue({ data: [] })
    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.text()).toContain('No locations yet')
  })

  it('renders location cards when locations exist', async () => {
    locationApi.getByBusiness.mockResolvedValue({ data: sampleLocations })
    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.text()).toContain('Main Branch')
    expect(wrapper.text()).toContain('Downtown')
  })

  it('shows Add Location button when business exists', async () => {
    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.find('button.btn-videx-primary').text()).toContain('Add Location')
  })

  it('calls locationApi.create on form submit', async () => {
    locationApi.getByBusiness.mockResolvedValue({ data: [] })
    locationApi.create.mockResolvedValue({ data: { id: 'new-1', name: 'Branch 3', address: '789 St', city: 'LA', country: 'US' } })

    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()

    // Trigger modal open
    await wrapper.find('button.btn-videx-primary').trigger('click')

    // Fill form
    const nameInput = wrapper.find('input[type="text"]')
    await nameInput.setValue('Branch 3')
    const allInputs = wrapper.findAll('input[type="text"]')
    await allInputs[1].setValue('789 Ave')
    await allInputs[2].setValue('LA')
    // country input
    await allInputs[4].setValue('US')

    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(locationApi.create).toHaveBeenCalledWith('biz-1', expect.objectContaining({ name: 'Branch 3' }))
  })

  it('calls locationApi.delete on delete click after confirm', async () => {
    locationApi.getByBusiness.mockResolvedValue({ data: sampleLocations })
    vi.stubGlobal('confirm', () => true)

    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()

    const deleteBtns = wrapper.findAll('button.btn-outline-danger')
    await deleteBtns[0].trigger('click')
    await flushPromises()

    expect(locationApi.delete).toHaveBeenCalledWith('biz-1', 'loc-1')
    vi.unstubAllGlobals()
  })

  it('opens edit modal with pre-filled data on edit click', async () => {
    locationApi.getByBusiness.mockResolvedValue({ data: sampleLocations })
    const wrapper = mountLocations({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()

    const editBtns = wrapper.findAll('button.btn-outline-primary')
    await editBtns[0].trigger('click')

    // After clicking edit, the form name input should have the location name
    const nameInput = wrapper.find('input[type="text"]')
    expect(nameInput.element.value).toBe('Main Branch')
    // Modal title should say Edit Location
    expect(wrapper.find('.modal-title').text()).toContain('Edit Location')
  })
})
