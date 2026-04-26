import { describe, it, expect } from 'vitest'
import { mount } from '@vue/test-utils'
import VideoCard from '@/components/video/VideoCard.vue'
import dayjs from 'dayjs'

function makeVideo(overrides = {}) {
  return {
    id: '1',
    title: 'Test Video',
    businessName: 'Test Business',
    viewCount: 1234,
    storeLocationName: 'Main Branch',
    city: 'New York',
    thumbnailPath: 'http://example.com/thumb.jpg',
    durationSeconds: 90,
    recordedAt: '2024-01-15T10:00:00Z',
    ...overrides,
  }
}

describe('VideoCard', () => {
  it('renders title, businessName, viewCount', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo() } })
    expect(wrapper.text()).toContain('Test Video')
    expect(wrapper.text()).toContain('Test Business')
    // formatViews converts 1234 → '1.2K'
    expect(wrapper.text()).toContain('1.2K')
  })

  it('renders location name when storeLocationName is provided', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ storeLocationName: 'Branch 2', city: 'LA' }) } })
    expect(wrapper.text()).toContain('Branch 2')
  })

  it('does NOT render location line when storeLocationName is null', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ storeLocationName: null }) } })
    // The location line uses v-if="video.storeLocationName", so it shouldn't be there
    expect(wrapper.find('p.text-muted.small.mb-2').exists()).toBe(false)
  })

  it('shows thumbnail image when thumbnailPath is provided', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ thumbnailPath: 'http://example.com/t.jpg' }) } })
    expect(wrapper.find('img').exists()).toBe(true)
    expect(wrapper.find('img').attributes('src')).toBe('http://example.com/t.jpg')
  })

  it('shows placeholder icon when thumbnailPath is null', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ thumbnailPath: null }) } })
    expect(wrapper.find('img').exists()).toBe(false)
    expect(wrapper.find('.video-thumbnail-placeholder').exists()).toBe(true)
  })

  it('emits watch event with the video object on click', async () => {
    const video = makeVideo()
    const wrapper = mount(VideoCard, { props: { video } })
    await wrapper.trigger('click')
    expect(wrapper.emitted('watch')).toBeTruthy()
    expect(wrapper.emitted('watch')[0][0]).toEqual(video)
  })

  it('formats duration 90s as 1:30', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ durationSeconds: 90 }) } })
    expect(wrapper.text()).toContain('1:30')
  })

  it('formats duration 0s as 0:00', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ durationSeconds: 0 }) } })
    expect(wrapper.text()).toContain('0:00')
  })

  it('formats date using dayjs relative time', () => {
    const wrapper = mount(VideoCard, { props: { video: makeVideo({ recordedAt: '2024-01-15T10:00:00Z' }) } })
    // VideoCard uses fromNow() which produces relative strings like "2 years ago"
    expect(wrapper.text()).toContain('ago')
  })
})
