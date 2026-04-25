import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import VideoBrowseView from '@/views/client/VideoBrowseView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

const sampleVideos = [
  { id: 'v1', title: 'Video One', businessName: 'Biz A', viewCount: 10, storeLocationName: 'Branch 1', city: 'NYC', thumbnailPath: null, durationSeconds: 60, recordedAt: '2024-01-01T10:00:00Z' },
  { id: 'v2', title: 'Video Two', businessName: 'Biz B', viewCount: 20, storeLocationName: null, city: 'LA', thumbnailPath: null, durationSeconds: 120, recordedAt: '2024-01-02T10:00:00Z' },
]

function mountBrowse(videos = [], pagination = { totalPages: 1, totalCount: 0 }, loading = false) {
  const i18n = makeI18n()
  return mount(VideoBrowseView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            video: { videos, loading, pagination },
          },
          stubActions: true,
        }),
        i18n,
      ],
      stubs: {
        RouterLink: { template: '<a><slot /></a>' },
        VideoPlayerModal: { template: '<div />', props: ['video'] },
      },
    },
  })
}

describe('VideoBrowseView', () => {
  it('renders VideoFilterBar component', () => {
    const wrapper = mountBrowse()
    expect(wrapper.find('.filter-bar').exists()).toBe(true)
  })

  it('renders VideoCard components when videos exist', async () => {
    const wrapper = mountBrowse(sampleVideos)
    await flushPromises()
    expect(wrapper.text()).toContain('Video One')
    expect(wrapper.text()).toContain('Video Two')
  })

  it('calls videoStore.fetchFiltered on mount', async () => {
    const wrapper = mountBrowse()
    await flushPromises()
    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()
    expect(videoStore.fetchFiltered).toHaveBeenCalled()
  })

  it('shows loading spinner when loading', () => {
    const wrapper = mountBrowse([], { totalPages: 0, totalCount: 0 }, true)
    expect(wrapper.find('.spinner-border').exists()).toBe(true)
  })

  it('shows empty state when no videos', async () => {
    const wrapper = mountBrowse([], { totalPages: 1, totalCount: 0 }, false)
    await flushPromises()
    expect(wrapper.text()).toContain('No videos found')
  })

  it('shows video grid when videos exist', async () => {
    const wrapper = mountBrowse(sampleVideos, { totalPages: 1, totalCount: 2 })
    await flushPromises()
    const cards = wrapper.findAll('.video-card')
    expect(cards.length).toBe(2)
  })

  it('pagination is hidden when totalPages <= 1', async () => {
    const wrapper = mountBrowse(sampleVideos, { totalPages: 1, totalCount: 2 })
    await flushPromises()
    expect(wrapper.find('.pagination').exists()).toBe(false)
  })

  it('pagination is shown when totalPages > 1', async () => {
    const wrapper = mountBrowse(sampleVideos, { totalPages: 3, totalCount: 36, hasNextPage: true, hasPreviousPage: false })
    await flushPromises()
    expect(wrapper.find('.pagination').exists()).toBe(true)
  })

  it('watchVideo sets selectedVideo with _ts timestamp', async () => {
    const wrapper = mountBrowse(sampleVideos, { totalPages: 1, totalCount: 2 })
    await flushPromises()
    const videoCard = wrapper.findComponent({ name: 'VideoCard' })
    await videoCard.vm.$emit('watch', sampleVideos[0])
    // selectedVideo should be set with _ts
    expect(wrapper.vm.selectedVideo).toBeTruthy()
    expect(wrapper.vm.selectedVideo._ts).toBeDefined()
    expect(wrapper.vm.selectedVideo.id).toBe('v1')
  })

  it('handleFilter resets page to 1 and calls fetchFiltered', async () => {
    const wrapper = mountBrowse(sampleVideos)
    await flushPromises()

    const { useVideoStore } = await import('@/stores/video')
    const videoStore = useVideoStore()

    const filterBar = wrapper.findComponent({ name: 'VideoFilterBar' })
    await filterBar.vm.$emit('filter', { searchTerm: 'test' })
    await flushPromises()

    expect(wrapper.vm.currentPage).toBe(1)
    expect(videoStore.fetchFiltered).toHaveBeenCalled()
  })
})
