import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import SubscriptionView from '@/views/owner/SubscriptionView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/subscriptions', () => ({
  subscriptionApi: {
    getMy: vi.fn().mockResolvedValue({ data: [] }),
    initiate: vi.fn().mockResolvedValue({ data: { approvalUrl: 'https://paypal.com/approve' } }),
    cancel: vi.fn().mockResolvedValue({}),
  }
}))

import { subscriptionApi } from '@/api/subscriptions'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

const activeSubscription = {
  id: 'sub-1',
  status: 0,
  planName: 'Monthly',
  amount: 40,
  startDate: '2024-01-01',
  nextBillingDate: '2024-02-01',
  paymentMethod: 'PayPal',
  businessName: 'My Biz',
}

function mountSub(myBusiness = null) {
  const i18n = makeI18n()
  return mount(SubscriptionView, {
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

describe('SubscriptionView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('shows loading spinner initially', () => {
    subscriptionApi.getMy.mockReturnValue(new Promise(() => {})) // never resolves
    const wrapper = mountSub()
    expect(wrapper.find('.spinner-border').exists()).toBe(true)
  })

  it('shows active subscription card when subscription exists (status 0)', async () => {
    subscriptionApi.getMy.mockResolvedValue({ data: [activeSubscription] })
    const wrapper = mountSub({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.find('.badge.bg-success').exists()).toBe(true)
    expect(wrapper.text()).toContain('Monthly')
    expect(wrapper.text()).toContain('$40')
  })

  it('shows plan selection when no active subscription', async () => {
    subscriptionApi.getMy.mockResolvedValue({ data: [] })
    const wrapper = mountSub({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.text()).toContain('$40')
    // PayPal flow — button says "Subscribe with PayPal"
    expect(wrapper.text()).toContain('Subscribe with PayPal')
  })

  it('calls subscriptionApi.initiate on PayPal subscribe', async () => {
    subscriptionApi.getMy.mockResolvedValue({ data: [] })
    subscriptionApi.initiate.mockResolvedValue({
      data: { approvalUrl: 'https://paypal.com/approve' }
    })
    // Prevent actual navigation
    vi.stubGlobal('location', { href: '' })

    const wrapper = mountSub({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()

    const subscribeBtn = wrapper.find('button.btn-videx-primary')
    await subscribeBtn.trigger('click')
    await flushPromises()

    expect(subscriptionApi.initiate).toHaveBeenCalledWith(
      expect.objectContaining({
        businessId: 'biz-1',
        paymentMethod: 'PayPal',
        paymentToken: null,
      })
    )
    vi.unstubAllGlobals()
  })

  it('calls subscriptionApi.cancel after confirm', async () => {
    subscriptionApi.getMy.mockResolvedValue({ data: [activeSubscription] })
    subscriptionApi.cancel.mockResolvedValue({})
    vi.stubGlobal('confirm', () => true)

    const wrapper = mountSub({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()

    const cancelBtn = wrapper.find('button.btn-outline-danger')
    await cancelBtn.trigger('click')
    await flushPromises()

    expect(subscriptionApi.cancel).toHaveBeenCalledWith('sub-1')
    vi.unstubAllGlobals()
  })

  it('shows create profile first message when no business', async () => {
    subscriptionApi.getMy.mockResolvedValue({ data: [] })
    const wrapper = mountSub(null)
    await flushPromises()
    expect(wrapper.text()).toContain('Create your business profile first')
  })
})
