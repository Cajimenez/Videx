import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import VideosView from '@/views/owner/VideosView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

// Mock both location and subscription APIs
vi.mock('@/api/locations', () => ({
  locationApi: { getByBusiness: vi.fn().mockResolvedValue({ data: [] }) }
}))

vi.mock('@/api/subscriptions', () => ({
  subscriptionApi: { getMy: vi.fn() }
}))

import { subscriptionApi } from '@/api/subscriptions'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountVideos(myBusiness = null, hasSub = false) {
  subscriptionApi.getMy.mockResolvedValue({
    data: hasSub ? [{ id: 'sub-1', status: 0 }] : []
  })

  return mount(VideosView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            business: { myBusiness, loading: false },
            video: { videos: [], loading: false },
          },
          stubActions: true,
        }),
        makeI18n(),
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('VideosView — subscription gating', () => {
  beforeEach(() => vi.clearAllMocks())

  it('hides upload button when no active subscription', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' }, false)
    await flushPromises()
    // The upload button should NOT be visible
    expect(wrapper.find('button.btn-videx-primary').exists()).toBe(false)
  })

  it('shows subscription warning when no active subscription', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' }, false)
    await flushPromises()
    expect(wrapper.find('.alert-warning').exists()).toBe(true)
    expect(wrapper.text()).toContain('active subscription')
  })

  it('shows upload button when active subscription exists', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' }, true)
    await flushPromises()
    expect(wrapper.find('button.btn-videx-primary').exists()).toBe(true)
  })

  it('does not show subscription warning when subscribed', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' }, true)
    await flushPromises()
    // Should not show "active subscription" warning (the business profile warning may still exist if no biz)
    const warnings = wrapper.findAll('.alert-warning')
    const subWarning = warnings.find(w => w.text().includes('active subscription'))
    expect(subWarning).toBeFalsy()
  })
})
