import { describe, it, expect, vi, beforeEach } from 'vitest'
import { mount, flushPromises } from '@vue/test-utils'
import { createTestingPinia } from '@pinia/testing'
import { createI18n } from 'vue-i18n'
import VideoWatchView from '@/views/client/VideoWatchView.vue'
import en from '@/i18n/en'
import es from '@/i18n/es'

// vi.mock factories are hoisted — do NOT reference variables defined below
vi.mock('vue-router', () => ({
  useRoute: () => ({ params: { id: 'vid-1' } }),
  RouterLink: { template: '<a><slot /></a>' },
}))

vi.mock('@/api/videos', () => ({
  videoApi: {
    getById: vi.fn(),
    getStreamUrl: vi.fn(),
    getByBusiness: vi.fn(),
  }
}))

vi.mock('@/api/comments', () => ({
  commentApi: {
    getByVideo: vi.fn(),
    create: vi.fn(),
    delete: vi.fn(),
  }
}))

import { videoApi } from '@/api/videos'
import { commentApi } from '@/api/comments'

const mockVideo = {
  id: 'vid-1',
  title: 'Test Video',
  description: 'Some description',
  businessId: 'biz-1',
  businessName: 'Test Biz',
  storeLocationName: 'Main Branch',
  recordedAt: '2024-01-01T10:00:00',
  viewCount: 42,
}

function makeI18n() {
  return createI18n({ legacy: false, locale: 'en', fallbackLocale: 'en', messages: { en, es } })
}

function mountView(isLoggedIn = false) {
  return mount(VideoWatchView, {
    global: {
      plugins: [
        createTestingPinia({
          initialState: {
            auth: {
              token: isLoggedIn ? 'tok' : null,
              user: isLoggedIn ? { id: 'u1', firstName: 'John', lastName: 'Doe', role: 'Client' } : null,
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

describe('VideoWatchView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    videoApi.getById.mockResolvedValue({ data: mockVideo })
    videoApi.getStreamUrl.mockResolvedValue({ data: { url: 'http://example.com/video.mp4' } })
    videoApi.getByBusiness.mockResolvedValue({ data: [] })
    commentApi.getByVideo.mockResolvedValue({ data: [] })
  })

  it('renders video title after load', async () => {
    const wrapper = mountView()
    await flushPromises()
    expect(wrapper.text()).toContain('Test Video')
  })

  it('shows login prompt when not authenticated', async () => {
    const wrapper = mountView(false)
    await flushPromises()
    expect(wrapper.text()).toContain('Sign in to leave a comment')
  })

  it('shows comment input when authenticated', async () => {
    const wrapper = mountView(true)
    await flushPromises()
    const input = wrapper.find('input[type="text"]')
    expect(input.exists()).toBe(true)
  })

  it('posts a comment when send button clicked', async () => {
    commentApi.create.mockResolvedValue({
      data: { id: 'c1', content: 'Great!', userId: 'u1', userFullName: 'John Doe', videoId: 'vid-1', createdAt: new Date().toISOString() }
    })

    const wrapper = mountView(true)
    await flushPromises()

    const input = wrapper.find('input[type="text"]')
    await input.setValue('Great!')
    const sendBtn = wrapper.find('button.btn-videx-primary')
    await sendBtn.trigger('click')
    await flushPromises()

    expect(commentApi.create).toHaveBeenCalledWith({ videoId: 'vid-1', content: 'Great!' })
  })

  it('shows "No comments yet" message when there are no comments', async () => {
    const wrapper = mountView()
    await flushPromises()
    expect(wrapper.text()).toContain('No comments yet')
  })
})
