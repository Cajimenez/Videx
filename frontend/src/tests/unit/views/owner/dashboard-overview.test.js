import { describe, it, expect, vi } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import DashboardOverview from '@/views/owner/DashboardOverview.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountDashboard(initialState = {}) {
  const i18n = makeI18n()
  return mount(DashboardOverview, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            auth: { token: 'tok', user: { firstName: 'Alice', lastName: 'Smith', role: 'BusinessOwner' } },
            business: { myBusiness: null, loading: false },
            video: { videos: [], loading: false, pagination: {} },
            ...initialState,
          },
          stubActions: true,
        }),
        i18n,
      ],
      stubs: {
        RouterLink: { template: '<a><slot /></a>' },
      },
    },
  })
}

describe('DashboardOverview', () => {
  it('shows welcome message with user firstName', () => {
    const wrapper = mountDashboard()
    expect(wrapper.text()).toContain('Alice')
  })

  it('shows greeting based on hour', () => {
    const wrapper = mountDashboard()
    const text = wrapper.text()
    // One of the greetings should be shown
    const hasGreeting =
      text.includes('Good morning') ||
      text.includes('Good afternoon') ||
      text.includes('Good evening')
    expect(hasGreeting).toBe(true)
  })

  it('shows 4 stat cards', () => {
    const wrapper = mountDashboard()
    const statCards = wrapper.findAll('.stat-card')
    expect(statCards.length).toBe(4)
  })

  it('shows stat cards with correct label keys translated', () => {
    const wrapper = mountDashboard()
    expect(wrapper.text()).toContain('Store Locations')
    expect(wrapper.text()).toContain('Total Videos')
    expect(wrapper.text()).toContain('Total Views')
    expect(wrapper.text()).toContain('Subscription')
  })

  it('shows 4 quick action cards', () => {
    const wrapper = mountDashboard()
    const actionCards = wrapper.findAll('.videx-card')
    expect(actionCards.length).toBe(4)
  })

  it('shows setup profile alert when no business', () => {
    const wrapper = mountDashboard({ business: { myBusiness: null } })
    expect(wrapper.find('.alert-info').exists()).toBe(true)
  })

  it('hides alert when business exists', () => {
    const wrapper = mountDashboard({
      business: { myBusiness: { id: '1', name: 'My Biz', locationCount: 2, videoCount: 5 } },
    })
    expect(wrapper.find('.alert-info').exists()).toBe(false)
  })

  it('calls bizStore.fetchMy on mount', async () => {
    const i18n = makeI18n()
    const wrapper = mount(DashboardOverview, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              auth: { token: 'tok', user: { firstName: 'Alice', role: 'BusinessOwner' } },
              business: { myBusiness: null },
              video: { videos: [] },
            },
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
    expect(bizStore.fetchMy).toHaveBeenCalled()
  })

  it('calls videoStore.fetchByBusiness when business exists', async () => {
    const i18n = makeI18n()
    const bizId = 'biz-123'
    const wrapper = mount(DashboardOverview, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              auth: { token: 'tok', user: { firstName: 'Alice', role: 'BusinessOwner' } },
              business: { myBusiness: { id: bizId, name: 'My Biz', locationCount: 0, videoCount: 0 } },
              video: { videos: [] },
            },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()
    expect(videoStore.fetchByBusiness).toHaveBeenCalledWith(bizId)
  })
})
