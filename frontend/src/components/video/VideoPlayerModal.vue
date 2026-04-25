<template>
  <div class="modal fade video-player-modal" id="videoPlayerModal" tabindex="-1" ref="modalEl">
    <div class="modal-dialog modal-xl modal-dialog-centered">
      <div class="modal-content bg-black">
        <div class="modal-header border-0">
          <h5 class="modal-title text-white fw-semibold">{{ video?.title }}</h5>
          <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" @click="cleanup"></button>
        </div>
        <div class="modal-body p-2">
          <!-- Loading spinner -->
          <div v-if="loading" class="text-center py-5">
            <div class="spinner-border text-light mb-3"></div>
            <p class="text-muted small">{{ $t('video.loadingVideos') }}</p>
          </div>

          <!-- Error state -->
          <div v-else-if="error" class="text-center py-5">
            <i class="bi bi-exclamation-triangle text-warning display-4 mb-3 d-block"></i>
            <p class="text-white">{{ error }}</p>
          </div>

          <!-- Video player -->
          <video
            v-else-if="streamUrl"
            :src="streamUrl"
            controls
            autoplay
            class="w-100 rounded"
            style="max-height: 70vh;"
            @error="onVideoError"
          >
            {{ $t('video.browserNotSupported') }}
          </video>
        </div>
        <div class="modal-footer border-0 text-muted" v-if="video && !loading">
          <small>
            <i class="bi bi-building me-1"></i>{{ video.businessName }}
            <span v-if="video.storeLocationName"> &middot; {{ video.storeLocationName }}</span>
            <span class="ms-3"><i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}</span>
            <span class="ms-3"><i class="bi bi-eye me-1"></i>{{ video.viewCount?.toLocaleString() }}</span>
          </small>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, watch } from 'vue'
import { Modal } from 'bootstrap'
import dayjs from 'dayjs'
import { videoApi } from '@/api/videos'

const props = defineProps({ video: Object })
const modalEl = ref(null)
const streamUrl = ref(null)
const loading = ref(false)
const error = ref(null)
let modalInstance = null

// Watch for any change in the video prop — including same object re-selected
watch(
  () => props.video,
  async (newVideo) => {
    if (!newVideo) return

    // Reset state
    streamUrl.value = null
    error.value = null
    loading.value = true

    // Show modal first so the user sees the spinner immediately
    if (!modalInstance) modalInstance = new Modal(modalEl.value)
    modalInstance.show()

    try {
      const { data } = await videoApi.getStreamUrl(newVideo.id)
      streamUrl.value = data.url
    } catch (e) {
      error.value = e.response?.data?.error || 'Could not load video stream.'
    } finally {
      loading.value = false
    }
  },
  { deep: true }
)

function onVideoError() {
  error.value = 'Failed to load video. The file may be missing or in an unsupported format.'
  streamUrl.value = null
}

function cleanup() {
  streamUrl.value = null
  error.value = null
  loading.value = false
}

function formatDate(date) {
  return dayjs(date).format('MMM D, YYYY HH:mm')
}
</script>
