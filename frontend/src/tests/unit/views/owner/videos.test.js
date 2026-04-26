import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import VideosView from '@/views/owner/VideosView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/locations', () => ({
  locationApi: {
    getByBusiness: vi.fn().mockResolvedValue({ data: [] }),
  }
}))

// Subscription mock — default to active so the upload button is visible in most tests
vi.mock('@/api/subscriptions', () => ({
  subscriptionApi: {
    getMy: vi.fn().mockResolvedValue({ data: [{ id: 'sub-1', status: 0 }] }),
  }
}))

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

const sampleVideos = [
  { id: 'v1', title: 'Video 1', storeLocationName: null, recordedAt: '2024-01-01', viewCount: 10, status: 1 },
  { id: 'v2', title: 'Video 2', storeLocationName: 'Branch A', recordedAt: '2024-01-02', viewCount: 20, status: 0 },
]

function mountVideos(myBusiness = null, videos = []) {
  const i18n = makeI18n()
  return mount(VideosView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            business: { myBusiness, loading: false },
            video: { videos, loading: false },
          },
          stubActions: true,
        }),
        i18n,
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('VideosView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('shows warning when no business', async () => {
    const wrapper = mountVideos(null)
    await flushPromises()
    expect(wrapper.find('.alert-warning').exists()).toBe(true)
  })

  it('shows upload form toggle button when business exists', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.find('button.btn-videx-primary').exists()).toBe(true)
    expect(wrapper.find('button.btn-videx-primary').text()).toContain('Upload Video')
  })

  it('shows upload form when Upload Video button is clicked', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    expect(wrapper.find('form').exists()).toBe(false)
    await wrapper.find('button.btn-videx-primary').trigger('click')
    expect(wrapper.find('form').exists()).toBe(true)
  })

  it('hides upload form when Cancel is clicked', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' })
    await flushPromises()
    await wrapper.find('button.btn-videx-primary').trigger('click')
    expect(wrapper.find('form').exists()).toBe(true)
    const cancelBtn = wrapper.find('button.btn-outline-secondary')
    await cancelBtn.trigger('click')
    expect(wrapper.find('form').exists()).toBe(false)
  })

  it('renders video grid when videos exist', async () => {
    const wrapper = mountVideos({ id: 'biz-1', name: 'My Biz' }, sampleVideos)
    await flushPromises()
    expect(wrapper.text()).toContain('Video 1')
    expect(wrapper.text()).toContain('Video 2')
  })

  it('calls videoStore.upload on form submit', async () => {
    const { locationApi } = await import('@/api/locations')
    locationApi.getByBusiness.mockResolvedValue({ data: [] })

    const i18n = makeI18n()
    const wrapper = mount(VideosView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              business: { myBusiness: { id: 'biz-1', name: 'My Biz' } },
              video: { videos: [], loading: false },
            },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    await wrapper.find('button.btn-videx-primary').trigger('click')

    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()
    videoStore.upload = vi.fn().mockResolvedValue({})
    videoStore.fetchByBusiness = vi.fn().mockResolvedValue([])

    // Fill form
    const titleInput = wrapper.find('input[type="text"]')
    await titleInput.setValue('My Upload')
    const dtInput = wrapper.find('input[type="datetime-local"]')
    await dtInput.setValue('2024-01-01T10:00')

    // Mock file input
    Object.defineProperty(wrapper.vm.fileInput, 'files', {
      value: [new File(['video'], 'test.mp4', { type: 'video/mp4' })],
      configurable: true,
    })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(videoStore.upload).toHaveBeenCalled()
  })

  it('calls videoStore.remove on delete after confirm', async () => {
    vi.stubGlobal('confirm', () => true)
    const i18n = makeI18n()
    const wrapper = mount(VideosView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              business: { myBusiness: { id: 'biz-1', name: 'My Biz' } },
              video: { videos: sampleVideos, loading: false },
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
    videoStore.remove = vi.fn().mockResolvedValue()

    const deleteBtns = wrapper.findAll('button.btn-outline-danger')
    await deleteBtns[0].trigger('click')
    await flushPromises()

    expect(videoStore.remove).toHaveBeenCalledWith('v1')
    vi.unstubAllGlobals()
  })

  it('shows success message after upload', async () => {
    const { locationApi } = await import('@/api/locations')
    locationApi.getByBusiness.mockResolvedValue({ data: [] })

    const i18n = makeI18n()
    const wrapper = mount(VideosView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              business: { myBusiness: { id: 'biz-1', name: 'My Biz' } },
              video: { videos: [], loading: false },
            },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    await wrapper.find('button.btn-videx-primary').trigger('click')

    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()
    videoStore.upload = vi.fn().mockResolvedValue({})
    videoStore.fetchByBusiness = vi.fn().mockResolvedValue([])

    const titleInput = wrapper.find('input[type="text"]')
    await titleInput.setValue('Upload Test')
    const dtInput = wrapper.find('input[type="datetime-local"]')
    await dtInput.setValue('2024-01-01T10:00')

    Object.defineProperty(wrapper.vm.fileInput, 'files', {
      value: [new File(['video'], 'test.mp4', { type: 'video/mp4' })],
      configurable: true,
    })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    // After successful upload, uploadSuccess is true - re-open form to verify
    // OR check the vm state directly since the form is hidden after success
    expect(wrapper.vm.uploadSuccess).toBe(true)
  })

  it('shows error on upload failure', async () => {
    const { locationApi } = await import('@/api/locations')
    locationApi.getByBusiness.mockResolvedValue({ data: [] })

    const i18n = makeI18n()
    const wrapper = mount(VideosView, {
      global: {
        plugins: [
          createTestingPinia({
            initialState: {
              business: { myBusiness: { id: 'biz-1', name: 'My Biz' } },
              video: { videos: [], loading: false },
            },
            stubActions: true,
          }),
          i18n,
        ],
        stubs: { RouterLink: { template: '<a><slot /></a>' } },
      },
    })
    await flushPromises()
    await wrapper.find('button.btn-videx-primary').trigger('click')

    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()
    videoStore.upload = vi.fn().mockRejectedValue({
      response: { data: { error: 'File too large' } }
    })

    const titleInput = wrapper.find('input[type="text"]')
    await titleInput.setValue('Fail Upload')
    const dtInput = wrapper.find('input[type="datetime-local"]')
    await dtInput.setValue('2024-01-01T10:00')

    Object.defineProperty(wrapper.vm.fileInput, 'files', {
      value: [new File(['video'], 'test.mp4', { type: 'video/mp4' })],
      configurable: true,
    })

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('.alert-danger').exists()).toBe(true)
    expect(wrapper.text()).toContain('File too large')
  })
})
