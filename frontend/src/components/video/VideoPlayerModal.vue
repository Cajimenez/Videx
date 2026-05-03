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

              <!-- Player (HLS + MP4) -->
              <HlsVideoPlayer
                v-else-if="streamUrl"
                :src="streamUrl"
                :autoplay="true"
                :controls="true"
                class="w-100 rounded"
                style="max-height:55vh;"
                @error="onVideoError"
              />

              <!-- Meta -->
              <div class="mt-2 small text-muted d-flex flex-wrap gap-3" v-if="video && !loading">
                <span><i class="bi bi-building me-1"></i>{{ video.businessName }}</span>
                <span v-if="video.storeLocationName"><i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}</span>
                <span v-if="video.zoneName"><i class="bi bi-camera-video me-1"></i>{{ video.zoneName }}</span>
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
                  <div class="comment-avatar-sm flex-shrink-0">
                    <img v-if="c.userProfilePictureUrl" :src="getMediaUrl(c.userProfilePictureUrl)"
                      class="w-100 h-100 rounded-circle" style="object-fit:cover;" />
                    <span v-else>{{ c.userFullName?.[0] || '?' }}</span>
                  </div>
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
                    <img v-if="c.isGif" :src="c.content" class="rounded-2 mt-1" style="max-width:180px;max-height:130px;" />
                    <p v-else class="mb-0 small text-light text-break" style="white-space:pre-wrap;">{{ c.content }}</p>
                  </div>
                </div>
              </div>

              <!-- Post comment input -->
              <div class="p-3 position-relative" style="border-top:1px solid var(--border);">
                <div v-if="auth.isLoggedIn" class="d-flex gap-2 align-items-center">
                  <div class="comment-avatar-sm flex-shrink-0">
                    <img v-if="auth.user?.profilePictureUrl" :src="getMediaUrl(auth.user.profilePictureUrl)"
                      class="w-100 h-100 rounded-circle" style="object-fit:cover;" />
                    <span v-else>{{ userInitials }}</span>
                  </div>
                  <div class="input-group input-group-sm flex-grow-1">
                    <input type="text" class="form-control"
                      :placeholder="$t('comment.placeholder')"
                      v-model="newComment"
                      @keyup.enter="postComment"
                      maxlength="1000" />
                    <button class="btn btn-sm px-2" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);"
                      type="button" @click.stop="toggleEmoji" title="Emoji">😊</button>
                    <button class="btn btn-sm px-2" style="background:var(--bg3);border:1px solid var(--border2);color:var(--gold);font-weight:700;font-size:.7rem;"
                      type="button" @click.stop="toggleGif" title="GIF">GIF</button>
                    <button class="btn btn-sm px-2" style="background:var(--gold);color:#000;border:none;"
                      @click="postComment" :disabled="!newComment.trim() || posting">
                      <span v-if="posting" class="spinner-border spinner-border-sm"></span>
                      <i v-else class="bi bi-send-fill"></i>
                    </button>
                  </div>
                </div>
                <!-- Emoji picker -->
                <div v-if="showEmoji" class="picker-popup-modal" v-click-outside="closeEmoji">
                  <EmojiPicker @select="insertEmoji" />
                </div>
                <!-- GIF picker -->
                <div v-if="showGif" class="picker-popup-modal" v-click-outside="closeGif">
                  <GifPicker @select="sendGif" />
                </div>
                <p v-if="!auth.isLoggedIn" class="text-muted small mb-0 text-center">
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
import { formatDateTime, fromNow as fromNowUtil } from '@/utils/dateUtils'
import { videoApi } from '@/api/videos'
import { commentApi } from '@/api/comments'
import { useAuthStore } from '@/stores/auth'
import { getMediaUrl } from '@/utils/media'
import EmojiPicker from '@/components/comments/EmojiPicker.vue'
import GifPicker from '@/components/comments/GifPicker.vue'
import HlsVideoPlayer from '@/components/video/HlsVideoPlayer.vue'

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
const showEmoji = ref(false)
const showGif = ref(false)
let modalInstance = null

function toggleEmoji() { showEmoji.value = !showEmoji.value; showGif.value = false }
function toggleGif() { showGif.value = !showGif.value; showEmoji.value = false }
function closeEmoji() { showEmoji.value = false }
function closeGif() { showGif.value = false }
function insertEmoji(emoji) { newComment.value += emoji }

async function sendGif(url) {
  showGif.value = false
  posting.value = true
  commentError.value = ''
  try {
    const { data } = await commentApi.create({ videoId: props.video.id, content: url, isGif: true })
    comments.value.unshift(data)
  } catch (e) {
    commentError.value = e.response?.data?.error || 'Failed to post GIF.'
  } finally {
    posting.value = false
  }
}

const vClickOutside = {
  mounted(el, binding) {
    el._clickOutside = (e) => { if (!el.contains(e.target)) binding.value(e) }
    document.addEventListener('click', el._clickOutside)
  },
  unmounted(el) { document.removeEventListener('click', el._clickOutside) }
}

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

function onVideoError(msg) {
  error.value = typeof msg === 'string' ? msg : 'Failed to load video.'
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
  return formatDateTime(date)
}

function fromNow(date) {
  return fromNowUtil(date)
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
  overflow: hidden;
}
.picker-popup-modal {
  position: absolute;
  bottom: calc(100% + 4px);
  left: 0;
  right: 0;
  z-index: 1060;
  display: flex;
  justify-content: flex-end;
  padding-right: 12px;
}
</style>
