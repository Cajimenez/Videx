import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import VideoPlayerModal from '@/components/video/VideoPlayerModal.vue'

// Mock the videos API
vi.mock('@/api/videos', () => ({
  videoApi: {
    getStreamUrl: vi.fn(),
  }
}))

import { videoApi } from '@/api/videos'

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

describe('VideoPlayerModal', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('shows loading spinner when video prop is set (before API resolves)', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mount(VideoPlayerModal, { props: { video: null } })
    // Change video prop to trigger watcher
    await wrapper.setProps({ video: makeVideo() })
    // Loading should be true immediately (before flushPromises)
    expect(wrapper.find('.spinner-border').exists()).toBe(true)
    await flushPromises()
  })

  it('shows video element when streamUrl is loaded', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const wrapper = mount(VideoPlayerModal, { props: { video: null } })
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.find('video').exists()).toBe(true)
    expect(wrapper.find('video').attributes('src')).toBe('http://stream.url/video.mp4')
  })

  it('shows error state when API call fails', async () => {
    videoApi.getStreamUrl.mockRejectedValue({
      response: { data: { error: 'Stream not available' } }
    })
    const wrapper = mount(VideoPlayerModal, { props: { video: null } })
    await wrapper.setProps({ video: makeVideo() })
    await flushPromises()
    expect(wrapper.text()).toContain('Stream not available')
    expect(wrapper.find('video').exists()).toBe(false)
  })

  it('calls videoApi.getStreamUrl with the video id', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const video = makeVideo({ id: 'abc-456' })
    const wrapper = mount(VideoPlayerModal, { props: { video: null } })
    await wrapper.setProps({ video })
    await flushPromises()
    expect(videoApi.getStreamUrl).toHaveBeenCalledWith('abc-456')
  })

  it('shows video title in modal header', async () => {
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://stream.url/video.mp4' } })
    const video = makeVideo({ title: 'My Special Video' })
    const wrapper = mount(VideoPlayerModal, { props: { video } })
    await flushPromises()
    expect(wrapper.find('.modal-title').text()).toBe('My Special Video')
  })
})
