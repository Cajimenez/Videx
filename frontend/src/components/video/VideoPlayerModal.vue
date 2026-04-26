<template>
  <div class="modal fade video-player-modal" id="videoPlayerModal" tabindex="-1" ref="modalEl">
    <div class="modal-dialog modal-xl modal-dialog-centered">
      <div class="modal-content" style="background:#0a0a12!important;border:1px solid var(--border)!important;">

        <!-- Header -->
        <div class="modal-header border-0 pb-1">
          <h5 class="modal-title fw-semibold text-truncate me-3">{{ video?.title }}</h5>
          <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" @click="cleanup"></button>
        </div>

        <div class="modal-body p-0">
          <div class="row g-0" style="min-height:400px">

            <!-- Left: video player -->
            <div class="col-lg-8 p-3">
              <!-- Loading -->
              <div v-if="loading" class="ratio ratio-16x9 bg-black rounded d-flex align-items-center justify-content-center">
                <div class="text-center">
                  <div class="spinner-border text-light mb-2"></div>
                  <p class="text-muted small">{{ $t('video.loadingVideos') }}</p>
                </div>
              </div>

              <!-- Error -->
              <div v-else-if="error" class="ratio ratio-16x9 bg-black rounded d-flex align-items-center justify-content-center">
                <div class="text-center px-4">
                  <i class="bi bi-exclamation-triangle text-warning display-4 d-block mb-2"></i>
                  <p class="text-white small">{{ error }}</p>
                </div>
              </div>

              <!-- Player -->
              <video v-else-if="streamUrl" :src="streamUrl" controls autoplay
                class="w-100 rounded" style="max-height:55vh;" @error="onVideoError">
                {{ $t('video.browserNotSupported') }}
              </video>

              <!-- Meta -->
              <div class="mt-2 small text-muted d-flex flex-wrap gap-3" v-if="video && !loading">
                <span><i class="bi bi-building me-1"></i>{{ video.businessName }}</span>
                <span v-if="video.storeLocationName"><i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}</span>
                <span><i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}</span>
                <span><i class="bi bi-eye me-1"></i>{{ video.viewCount?.toLocaleString() }}</span>
              </div>
            </div>

            <!-- Right: comments -->
            <div class="col-lg-4 d-flex flex-column" style="max-height:65vh;border-left:1px solid var(--border);">
              <div class="p-3" style="border-bottom:1px solid var(--border);">
                <span class="fw-semibold small" style="color:var(--text);">
                  <i class="bi bi-chat-dots me-2" style="color:var(--gold);"></i>
                  {{ $t('comment.title') }} <span class="text-muted">({{ comments.length }})</span>
                </span>
              </div>

              <!-- Comment list (scrollable) -->
              <div class="flex-grow-1 overflow-auto p-3 d-flex flex-column gap-3">
                <div v-if="loadingComments" class="text-center py-3">
                  <div class="spinner-border spinner-border-sm text-secondary"></div>
                </div>
                <p v-else-if="comments.length === 0" class="text-muted small text-center mt-3">
                  {{ $t('comment.noComments') }}
                </p>
                <div v-for="c in comments" :key="c.id" class="d-flex gap-2">
                  <div class="comment-avatar-sm flex-shrink-0">{{ c.userFullName?.[0] || '?' }}</div>
                  <div class="flex-grow-1 min-w-0">
                    <div class="d-flex align-items-center gap-2 mb-1">
                      <span class="fw-semibold small text-light">{{ c.userFullName }}</span>
                      <span class="text-muted" style="font-size:.7rem">{{ fromNow(c.createdAt) }}</span>
                      <button v-if="auth.user?.id === c.userId"
                        class="btn btn-sm btn-link text-danger p-0 ms-auto"
                        @click="deleteComment(c.id)">
                        <i class="bi bi-trash3" style="font-size:.7rem"></i>
                      </button>
                    </div>
                    <p class="mb-0 small text-light text-break">{{ c.content }}</p>
                  </div>
                </div>
              </div>

              <!-- Post comment input -->
              <div class="p-3" style="border-top:1px solid var(--border);">
                <div v-if="auth.isLoggedIn" class="d-flex gap-2 align-items-center">
                  <div class="comment-avatar-sm flex-shrink-0">{{ userInitials }}</div>
                  <div class="input-group input-group-sm">
                    <input type="text" class="form-control"
                      :placeholder="$t('comment.placeholder')"
                      v-model="newComment"
                      @keyup.enter="postComment"
                      maxlength="1000" />
                    <button class="btn btn-sm px-2" style="background:var(--gold);color:#000;border:none;"
                      @click="postComment"
                      :disabled="!newComment.trim() || posting">
                      <span v-if="posting" class="spinner-border spinner-border-sm"></span>
                      <i v-else class="bi bi-send-fill"></i>
                    </button>
                  </div>
                </div>
                <p v-else class="text-muted small mb-0 text-center">
                  <RouterLink to="/login" style="color:var(--gold);" @click="closeModal">
                    {{ $t('comment.loginToComment') }}
                  </RouterLink>
                </p>
                <p v-if="commentError" class="text-danger small mt-1 mb-0">{{ commentError }}</p>
              </div>
            </div>

          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { Modal } from 'bootstrap'
import dayjs from 'dayjs'
import relativeTime from 'dayjs/plugin/relativeTime'
import { videoApi } from '@/api/videos'
import { commentApi } from '@/api/comments'
import { useAuthStore } from '@/stores/auth'

dayjs.extend(relativeTime)

const props = defineProps({ video: Object })

const auth = useAuthStore()
const modalEl = ref(null)
const streamUrl = ref(null)
const loading = ref(false)
const error = ref(null)
const comments = ref([])
const loadingComments = ref(false)
const newComment = ref('')
const posting = ref(false)
const commentError = ref('')
let modalInstance = null

const userInitials = computed(() => {
  const f = auth.user?.firstName?.[0] || ''
  const l = auth.user?.lastName?.[0] || ''
  return `${f}${l}`.toUpperCase() || '?'
})

watch(
  () => props.video,
  async (newVideo) => {
    if (!newVideo) return
    streamUrl.value = null
    error.value = null
    comments.value = []
    newComment.value = ''
    commentError.value = ''
    loading.value = true

    if (!modalInstance) modalInstance = new Modal(modalEl.value)
    modalInstance.show()

    try {
      const [urlResp] = await Promise.all([
        videoApi.getStreamUrl(newVideo.id),
        loadComments(newVideo.id)
      ])
      streamUrl.value = urlResp.data.url
    } catch (e) {
      error.value = e.response?.data?.error || 'Could not load video stream.'
    } finally {
      loading.value = false
    }
  },
  { deep: true }
)

async function loadComments(videoId) {
  loadingComments.value = true
  try {
    const { data } = await commentApi.getByVideo(videoId)
    comments.value = data
  } finally {
    loadingComments.value = false
  }
}

async function postComment() {
  if (!newComment.value.trim() || posting.value) return
  posting.value = true
  commentError.value = ''
  try {
    const { data } = await commentApi.create({
      videoId: props.video.id,
      content: newComment.value.trim()
    })
    comments.value.unshift(data)
    newComment.value = ''
  } catch (e) {
    commentError.value = e.response?.data?.error || 'Failed to post comment.'
  } finally {
    posting.value = false
  }
}

async function deleteComment(id) {
  try {
    await commentApi.delete(id)
    comments.value = comments.value.filter(c => c.id !== id)
  } catch { /* ignore */ }
}

function closeModal() {
  modalInstance?.hide()
}

function onVideoError() {
  error.value = 'Failed to load video.'
  streamUrl.value = null
}

function cleanup() {
  streamUrl.value = null
  error.value = null
  loading.value = false
  comments.value = []
  newComment.value = ''
}

function formatDate(date) {
  return dayjs(date).format('MMM D, YYYY HH:mm')
}

function fromNow(date) {
  return dayjs(date).fromNow()
}
</script>

<style scoped>
.comment-avatar-sm {
  width: 28px; height: 28px;
  background: var(--videx-gradient);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: .65rem; font-weight: 700; color: #fff;
  flex-shrink: 0;
}
</style>
