import { describe, it, expect } from 'vitest'
import { mount } from '@vue/test-utils'
import VideoFilterBar from '@/components/filters/VideoFilterBar.vue'

describe('VideoFilterBar', () => {
  it('renders all filter fields', () => {
    const wrapper = mount(VideoFilterBar)
    expect(wrapper.find('input[type="text"].form-control.border-start-0').exists()).toBe(true)
    expect(wrapper.find('input[type="date"]:first-of-type').exists()).toBe(true)
    expect(wrapper.find('input[type="time"]').exists()).toBe(true)
    // city input
    const textInputs = wrapper.findAll('input[type="text"]')
    expect(textInputs.length).toBeGreaterThanOrEqual(2)
  })

  it('emits filter with non-empty searchTerm', async () => {
    const wrapper = mount(VideoFilterBar)
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('camera')
    await searchInput.trigger('input')
    const emitted = wrapper.emitted('filter')
    expect(emitted).toBeTruthy()
    const lastEmit = emitted[emitted.length - 1][0]
    expect(lastEmit.searchTerm).toBe('camera')
  })

  it('emits filter with multiple active filters', async () => {
    const wrapper = mount(VideoFilterBar)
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
    const wrapper = mount(VideoFilterBar)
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
    const wrapper = mount(VideoFilterBar)
    const searchInput = wrapper.find('input[type="text"].form-control.border-start-0')
    await searchInput.setValue('test')
    await searchInput.trigger('input')

    const emitted = wrapper.emitted('filter')
    const lastEmit = emitted[emitted.length - 1][0]
    expect(Object.keys(lastEmit)).not.toContain('dateFrom')
    expect(Object.keys(lastEmit)).not.toContain('dateTo')
    expect(Object.keys(lastEmit)).not.toContain('city')
  })
})
