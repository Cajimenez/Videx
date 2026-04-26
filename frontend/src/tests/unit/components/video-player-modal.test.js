import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import VideoPlayerModal from '@/components/video/VideoPlayerModal.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

vi.mock('@/api/videos', () => ({
  videoApi: {
    getStreamUrl: vi.fn(),
  }
}))

vi.mock('@/api/comments', () => ({
  commentApi: {
    getByVideo: vi.fn(),
    create: vi.fn(),
    delete: vi.fn(),
  }
}))

// Bootstrap Modal is not available in jsdom — stub it out
// Must use a regular function (not arrow) because the component calls `new Modal()`
vi.mock('bootstrap', () => ({
  Modal: vi.fn(function () {
    this.show = vi.fn()
    this.hide = vi.fn()
  })
}))

import { videoApi } from '@/api/videos'
import { commentApi } from '@/api/comments'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function makeVideo(overrides = {}) {
  return {
    id: 'video-123',
    title: 'Test Stream',
    businessName: 'My Business',
    storeLocationName: null,
    recordedAt: '2024-01-01T00:00:00Z',
    viewCount: 5,
    ...overrides,
  }
}

function mountModal(isLoggedIn = false) {
  return mount(VideoPlayerModal, {
    props: { video: null },
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            auth: {
              token: isLoggedIn ? 'tok' : null,
              user: isLoggedIn ? { id: 'u1', firstName: 'Alice', lastName: 'Smith', role: 'Client' } : null,
            }
          },
          stubActions: false,
        }),
        makeI18n(),
      ],
      stubs: { RouterLink: { template: '<a><slot /></a>' } },
    },
  })
}

describe('VideoPlayerModal', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    commentApi.getByVideo.mockResolvedValue({ data: [] })
  })

  it('shows loading spinner when video prop changes (before API resolves)', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo() })
    // Loading should be true immediately (before flushPromises)
    expect(wrapper.find('.spinner-border').exists()).toBe(true)
    await flushPromises()
  })

  it('shows video element after stream URL is loaded', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.find('video').exists()).toBe(true)
    expect(wrapper.find('video').attributes('src')).toBe('http://stream.url/video.mp4')
  })

  it('shows error message when stream URL fetch fails', async () => {
    videoApi.getStreamUrl.mockRejectedValue({
      response: { data: { error: 'Stream not available' } }
    })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.text()).toContain('Stream not available')
    expect(wrapper.find('video').exists()).toBe(false)
  })

  it('calls videoApi.getStreamUrl with the video id', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const video = makeVideo({ id: 'abc-456' })
    const wrapper = mountModal()
    await wrapper.setProps({ video })
    await flushPromises()
    expect(videoApi.getStreamUrl).toHaveBeenCalledWith('abc-456')
  })

  it('shows video title in modal header', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const video = makeVideo({ title: 'My Special Video' })
    const wrapper = mountModal()
    await wrapper.setProps({ video })
    await flushPromises()
    expect(wrapper.find('.modal-title').text()).toBe('My Special Video')
  })

  it('calls commentApi.getByVideo with the video id', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo({ id: 'video-999' }) })
    await flushPromises()
    expect(commentApi.getByVideo).toHaveBeenCalledWith('video-999')
  })

  it('shows "no comments" message when comment list is empty', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    commentApi.getByVideo.mockResolvedValue({ data: [] })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.text()).toContain('No comments yet')
  })

  it('renders loaded comments in the panel', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    commentApi.getByVideo.mockResolvedValue({
      data: [
        { id: 'c1', content: 'Awesome!', userId: 'u2', userFullName: 'Bob Jones', videoId: 'video-123', createdAt: new Date().toISOString() }
      ]
    })
    const wrapper = mountModal()
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.text()).toContain('Awesome!')
    expect(wrapper.text()).toContain('Bob Jones')
  })

  it('shows login prompt in comment panel when not authenticated', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mountModal(false)
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.text()).toContain('Sign in to leave a comment')
  })

  it('shows comment input when authenticated', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mountModal(true)
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.find('input[type="text"]').exists()).toBe(true)
  })

  it('posts a comment and adds it to the list', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    commentApi.create.mockResolvedValue({
      data: { id: 'c2', content: 'Nice!', userId: 'u1', userFullName: 'Alice Smith', videoId: 'video-123', createdAt: new Date().toISOString() }
    })
    const wrapper = mountModal(true)
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()

    const input = wrapper.find('input[type="text"]')
    await input.setValue('Nice!')
    await wrapper.find('button.btn-primary').trigger('click')
    await flushPromises()

    expect(commentApi.create).toHaveBeenCalledWith({ videoId: 'video-123', content: 'Nice!' })
    expect(wrapper.text()).toContain('Nice!')
  })
})
