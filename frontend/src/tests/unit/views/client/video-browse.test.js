import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import { createRouter, createMemoryHistory } from 'vue-router'
import en from '@/i18n/en'
import es from '@/i18n/es'

const mockBusinessApi = { getAll: vi.fn() }
const mockLocationApi = { getByBusiness: vi.fn() }
const mockZoneApi = { getByLocation: vi.fn() }
const mockOcsApi = { getDayAvailability: vi.fn(), getTimeline: vi.fn() }
const mockCommentApi = { list: vi.fn(), create: vi.fn() }

vi.mock('@/api/businesses', () => ({ businessApi: mockBusinessApi }))
vi.mock('@/api/locations', () => ({ locationApi: mockLocationApi }))
vi.mock('@/api/zones', () => ({ zoneApi: mockZoneApi }))
vi.mock('@/api/ocs', () => ({ ocsApi: mockOcsApi }))
vi.mock('@/api/comments', () => ({ commentApi: mockCommentApi }))
vi.mock('@/utils/media', () => ({ getMediaUrl: vi.fn(u => u) }))
vi.mock('@/utils/dateUtils', () => ({ fromNow: vi.fn(() => 'just now') }))
vi.mock('@panzoom/panzoom', () => ({ default: vi.fn(() => ({ pan: vi.fn(), zoom: vi.fn(), reset: vi.fn(), destroy: vi.fn(), getScale: vi.fn(() => 1) })) }))

const sampleBusinesses = [
  { id: 'b1', name: 'Sports Arena' },
  { id: 'b2', name: 'Gym Central' },
]

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function makeRouter() {
  return createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/videos', name: 'videos', component: { template: '<div />' } }],
  })
}

async function mountBrowse() {
  const router = makeRouter()
  await router.push('/videos')
  // Dynamic import so mocks are registered first
  const { default: VideoBrowseView } = await import('@/views/client/VideoBrowseView.vue')
  return mount(VideoBrowseView, {
    global: {
      plugins: [
        createTestingPinia({ initialState: { auth: { user: null, token: null } }, stubActions: true }),
        makeI18n(),
        router,
      ],
      stubs: {
        RouterLink: { template: '<a><slot /></a>' },
        RouterView: { template: '<div />' },
        HlsVideoPlayer: { template: '<video class="hls-stub" />' },
        EmojiPicker: { template: '<div />' },
        GifPicker: { template: '<div />' },
        Teleport: { template: '<div><slot /></div>' },
      },
    },
  })
}

describe('VideoBrowseView (OCS player)', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    mockBusinessApi.getAll.mockResolvedValue({ data: { items: sampleBusinesses } })
    mockLocationApi.getByBusiness.mockResolvedValue({ data: [] })
    mockZoneApi.getByLocation.mockResolvedValue({ data: [] })
    mockOcsApi.getDayAvailability.mockResolvedValue({ data: {} })
    mockOcsApi.getTimeline.mockResolvedValue({ data: { sessions: [] } })
    mockCommentApi.list.mockResolvedValue({ data: [] })
  })

  it('renders the Browse Videos heading', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    expect(wrapper.text()).toContain('Browse Videos')
  })

  it('renders the OCS filter bar', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    expect(wrapper.find('.ocs-filters').exists()).toBe(true)
  })

  it('renders business dropdown', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    const selects = wrapper.findAll('select.ocs-control')
    expect(selects.length).toBeGreaterThanOrEqual(1)
  })

  it('location dropdown is disabled when no business is selected', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    const selects = wrapper.findAll('select.ocs-control')
    expect(selects[1].element.disabled).toBe(true)
  })

  it('zone dropdown is disabled when no location is selected', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    const selects = wrapper.findAll('select.ocs-control')
    expect(selects[2].element.disabled).toBe(true)
  })

  it('date input is disabled when no zone is selected', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    const dateInput = wrapper.find('input[type="date"]')
    expect(dateInput.element.disabled).toBe(true)
  })

  it('search button is disabled when no time block is selected', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    const searchBtn = wrapper.find('button.ocs-button')
    expect(searchBtn.element.disabled).toBe(true)
  })

  it('stage panel is hidden on initial load', async () => {
    const wrapper = await mountBrowse()
    await flushPromises()
    expect(wrapper.find('.ocs-stage').exists()).toBe(false)
  })

  it('loads businesses on mount', async () => {
    await mountBrowse()
    await flushPromises()
    expect(mockBusinessApi.getAll).toHaveBeenCalled()
  })
})
