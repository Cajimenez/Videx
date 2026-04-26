import { describe, it, expect, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { createI18n } from 'vue-i18n'
import VideoFilterBar from '@/components/filters/VideoFilterBar.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

// Suppress API calls from onMounted (load businesses)
vi.mock('@/api/businesses', () => ({
  businessApi: { getAll: vi.fn().mockResolvedValue({ data: { items: [] } }) }
}))
vi.mock('@/api/locations', () => ({
  locationApi: { getByBusiness: vi.fn().mockResolvedValue({ data: [] }) }
}))

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountBar() {
  return mount(VideoFilterBar, {
    global: { plugins: [makeI18n()] }
  })
}

describe('VideoFilterBar', () => {
  it('renders all filter fields', () => {
    const wrapper = mountBar()
    // Search text input
    expect(wrapper.find('input[type="text"].form-control.border-start-0').exists()).toBe(true)
    // Two date inputs (From / To)
    const dateInputs = wrapper.findAll('input[type="date"]')
    expect(dateInputs.length).toBe(2)
    // Business and Location dropdowns
    const selects = wrapper.findAll('select')
    expect(selects.length).toBeGreaterThanOrEqual(2)
    // Clear button
    expect(wrapper.find('button.btn-outline-secondary').exists()).toBe(true)
  })

  it('emits filter with non-empty searchTerm', async () => {
    const wrapper = mountBar()
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('camera')
    await searchInput.trigger('input')
    const emitted = wrapper.emitted('filter')
    expect(emitted).toBeTruthy()
    const lastEmit = emitted[emitted.length - 1][0]
    expect(lastEmit.searchTerm).toBe('camera')
  })

  it('emits filter with multiple active filters', async () => {
    const wrapper = mountBar()
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('test')
    await searchInput.trigger('input')

    const dateInputs = wrapper.findAll('input[type="date"]')
    await dateInputs[0].setValue('2024-01-01')
    await dateInputs[0].trigger('change')

    const emitted = wrapper.emitted('filter')
    const lastEmit = emitted[emitted.length - 1][0]
    expect(lastEmit.searchTerm).toBe('test')
    expect(lastEmit.dateFrom).toBe('2024-01-01')
  })

  it('clear button resets all filters and emits empty object', async () => {
    const wrapper = mountBar()
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('test')
    await searchInput.trigger('input')

    const clearBtn = wrapper.find('button.btn-outline-secondary')
    await clearBtn.trigger('click')

    const emitted = wrapper.emitted('filter')
    const lastEmit = emitted[emitted.length - 1][0]
    expect(lastEmit).toEqual({})
  })

  it('empty fields are NOT included in emitted params', async () => {
    const wrapper = mountBar()
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('test')
    await searchInput.trigger('input')

    const emitted = wrapper.emitted('filter')
    const lastEmit = emitted[emitted.length - 1][0]
    expect(Object.keys(lastEmit)).not.toContain('dateFrom')
    expect(Object.keys(lastEmit)).not.toContain('dateTo')
    expect(Object.keys(lastEmit)).not.toContain('businessId')
    expect(Object.keys(lastEmit)).not.toContain('storeLocationId')
  })
})
