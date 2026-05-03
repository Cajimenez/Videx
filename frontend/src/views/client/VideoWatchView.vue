<template>
  <div v-if="video" class="container py-4">
    <div class="row g-4">
      <!-- Main player column -->
      <div class="col-lg-8">
        <!-- Video player -->
        <div class="bg-black rounded-3 mb-3" style="aspect-ratio:16/9">
          <HlsVideoPlayer
            v-if="streamUrl"
            :src="streamUrl"
            :autoplay="true"
            :controls="true"
            class="w-100 h-100 rounded-3"
            @error="onVideoError"
          />
          <div v-else-if="videoError" class="w-100 h-100 d-flex flex-column align-items-center justify-content-center gap-2">
            <i class="bi bi-exclamation-triangle text-warning" style="font-size:2rem;"></i>
            <p class="text-muted small mb-0">{{ videoError }}</p>
          </div>
          <div v-else class="w-100 h-100 d-flex align-items-center justify-content-center">
            <div class="spinner-border text-light"></div>
          </div>
        </div>

        <!-- Meta -->
        <div class="d-flex justify-content-between align-items-start mb-2 gap-3 flex-wrap">
          <h4 class="fw-bold mb-0" style="color:#fff;">{{ video.title }}</h4>
          <button class="btn btn-sm flex-shrink-0"
            style="background:rgba(240,165,0,.12);border:1px solid rgba(240,165,0,.3);color:var(--gold);"
            @click="downloadVideo" :disabled="downloading">
            <span v-if="downloading" class="spinner-border spinner-border-sm me-1"></span>
            <i v-else class="bi bi-download me-1"></i>
            {{ downloading ? 'Downloading...' : 'Download' }}
          </button>
        </div>
        <div class="d-flex gap-3 flex-wrap text-muted small mb-3">
          <span><i class="bi bi-building me-1"></i>{{ video.businessName }}</span>
          <span v-if="video.storeLocationName"><i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}</span>
          <span><i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}</span>
          <span><i class="bi bi-eye me-1"></i>{{ video.viewCount.toLocaleString() }}</span>
        </div>
        <p class="text-muted" v-if="video.description">{{ video.description }}</p>

        <!-- Comments section -->
        <hr />
        <div class="comments-section">
          <h6 class="fw-bold mb-3" style="color:#fff;">
            <i class="bi bi-chat-dots me-2" style="color:var(--gold);"></i>
            {{ $t('comment.title') }} ({{ comments.length }})
          </h6>

          <!-- Post comment form -->
          <div v-if="auth.isLoggedIn" class="d-flex gap-3 mb-4">
            <!-- User avatar -->
            <div class="comment-avatar flex-shrink-0" style="width:36px;height:36px;">
              <img v-if="auth.user?.profilePictureUrl" :src="getMediaUrl(auth.user.profilePictureUrl)"
                class="w-100 h-100 rounded-circle" style="object-fit:cover;" />
              <span v-else>{{ userInitials }}</span>
            </div>
            <div class="flex-grow-1 position-relative">
              <div class="input-group">
                <input type="text" class="form-control" v-model="newComment"
                  :placeholder="$t('comment.placeholder')"
                  @keyup.enter="postComment"
                  maxlength="1000" />
                <!-- Emoji button -->
                <button class="btn" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);"
                  @click.stop="toggleEmoji" type="button" title="Emoji">
                  😊
                </button>
                <!-- GIF button -->
                <button class="btn" style="background:var(--bg3);border:1px solid var(--border2);color:var(--gold);font-weight:700;font-size:.75rem;"
                  @click.stop="toggleGif" type="button" title="GIF">
                  GIF
                </button>
                <button class="btn btn-videx-primary" @click="postComment" :disabled="!newComment.trim() || posting">
                  <span v-if="posting" class="spinner-border spinner-border-sm"></span>
                  <i v-else class="bi bi-send-fill"></i>
                </button>
              </div>
              <!-- Emoji picker -->
              <div v-if="showEmoji" class="picker-popup" v-click-outside="closeEmoji">
                <EmojiPicker @select="insertEmoji" />
              </div>
              <!-- GIF picker -->
              <div v-if="showGif" class="picker-popup" v-click-outside="closeGif">
                <GifPicker @select="sendGif" />
              </div>
              <div v-if="commentError" class="text-danger small mt-1">{{ commentError }}</div>
            </div>
          </div>
          <div v-else class="mb-4 small p-3 rounded-3" style="background:var(--bg2);border:1px solid var(--border);">
            <RouterLink to="/login" style="color:var(--gold);" class="fw-semibold">{{ $t('comment.loginToComment') }}</RouterLink>
          </div>

          <!-- Comment list -->
          <div v-if="loadingComments" class="text-center py-3">
            <div class="spinner-border spinner-border-sm" style="color:var(--gold);"></div>
          </div>
          <div v-else-if="comments.length === 0" class="text-muted small py-2">
            {{ $t('comment.noComments') }}
          </div>
          <div v-else class="d-flex flex-column gap-3">
            <div v-for="c in comments" :key="c.id" class="d-flex gap-3">
              <div class="comment-avatar flex-shrink-0" style="width:36px;height:36px;">
                <img v-if="c.userProfilePictureUrl" :src="getMediaUrl(c.userProfilePictureUrl)"
                  class="w-100 h-100 rounded-circle" style="object-fit:cover;" />
                <span v-else>{{ c.userFullName?.[0] || '?' }}</span>
              </div>
              <div class="flex-grow-1">
                <div class="d-flex align-items-center gap-2 mb-1">
                  <span class="fw-semibold small" style="color:#fff;">{{ c.userFullName }}</span>
                  <span class="text-muted" style="font-size:.75rem">{{ fromNow(c.createdAt) }}</span>
                  <button v-if="auth.user?.id === c.userId"
                    class="btn btn-sm btn-link p-0 ms-auto" style="color:#f87171;"
                    @click="deleteComment(c.id)">
                    <i class="bi bi-trash3 small"></i>
                  </button>
                </div>
                <!-- GIF comment -->
                <img v-if="c.isGif" :src="c.content" class="rounded-2 mt-1" style="max-width:220px;max-height:160px;" />
                <!-- Text comment -->
                <p v-else class="mb-0 small" style="white-space:pre-wrap;">{{ c.content }}</p>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Sidebar: related videos -->
      <div class="col-lg-4">
        <h6 class="fw-bold mb-3" style="color:#fff;">{{ $t('video.moreFrom') }} {{ video.businessName }}</h6>
        <div class="d-flex flex-column gap-2">
          <RouterLink :to="`/videos/${v.id}/watch`" v-for="v in relatedVideos" :key="v.id"
            class="text-decoration-none">
            <div class="videx-card p-2 d-flex gap-2 align-items-center hover-lift">
              <div class="flex-shrink-0 rounded-2 overflow-hidden bg-dark d-flex align-items-center justify-content-center"
                style="width:90px;height:54px;">
                <i class="bi bi-camera-video text-white"></i>
              </div>
              <div class="min-w-0">
                <p class="small fw-semibold mb-0 text-truncate" style="color:#fff;">{{ v.title }}</p>
                <small class="text-muted">{{ fromNow(v.recordedAt) }}</small>
              </div>
            </div>
          </RouterLink>
          <p v-if="relatedVideos.length === 0" class="text-muted small">{{ $t('video.noRelated') }}</p>
        </div>
      </div>
    </div>
  </div>
  <div v-else class="text-center py-5">
    <div class="spinner-border text-primary"></div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { videoApi } from '@/api/videos'
import { commentApi } from '@/api/comments'
import { useAuthStore } from '@/stores/auth'
import { getMediaUrl } from '@/utils/media'
import EmojiPicker from '@/components/comments/EmojiPicker.vue'
import GifPicker from '@/components/comments/GifPicker.vue'
import HlsVideoPlayer from '@/components/video/HlsVideoPlayer.vue'
import dayjs from 'dayjs'
import relativeTime from 'dayjs/plugin/relativeTime'
import { formatDateTime, fromNow as fromNowUtil } from '@/utils/dateUtils'

dayjs.extend(relativeTime)

const route = useRoute()
const auth = useAuthStore()

const video = ref(null)
const streamUrl = ref(null)
const videoError = ref(null)
const relatedVideos = ref([])
const comments = ref([])
const loadingComments = ref(false)
const newComment = ref('')
const posting = ref(false)
const commentError = ref('')
const downloading = ref(false)
const showEmoji = ref(false)
const showGif = ref(false)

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
    const { data } = await commentApi.create({ videoId: route.params.id, content: url, isGif: true })
    comments.value.unshift(data)
  } catch (e) {
    commentError.value = e.response?.data?.error || 'Failed to post GIF.'
  } finally {
    posting.value = false
  }
}

// Click-outside directive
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

onMounted(async () => {
  try {
    const { data } = await videoApi.getById(route.params.id)
    video.value = data
    const [urlResp, relatedResp] = await Promise.all([
      videoApi.getStreamUrl(route.params.id),
      videoApi.getByBusiness(data.businessId)
    ])
    streamUrl.value = urlResp.data.url
    relatedVideos.value = relatedResp.data.filter(v => v.id !== data.id).slice(0, 6)
    await loadComments()
  } catch (e) {
    console.error(e)
  }
})

async function loadComments() {
  loadingComments.value = true
  try {
    const { data } = await commentApi.getByVideo(route.params.id)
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
    const { data } = await commentApi.create({ videoId: route.params.id, content: newComment.value.trim() })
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

async function downloadVideo() {
  if (!streamUrl.value || downloading.value) return
  downloading.value = true
  try {
    const response = await fetch(streamUrl.value)
    const blob = await response.blob()
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = video.value.fileName || `${video.value.title}.mp4`
    document.body.appendChild(a)
    a.click()
    document.body.removeChild(a)
    URL.revokeObjectURL(url)
  } catch (e) {
    console.error('Download failed', e)
  } finally {
    downloading.value = false
  }
}

function formatDate(date) {
  return formatDateTime(date)
}

function onVideoError(msg) {
  videoError.value = typeof msg === 'string' ? msg : 'Failed to load video.'
  streamUrl.value = null
}

function fromNow(date) {
  return fromNowUtil(date)
}
</script>

<style scoped>
.comment-avatar {
  width: 36px; height: 36px;
  background: var(--videx-gradient);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: .8rem; font-weight: 700; color: #fff;
  flex-shrink: 0;
}
.hover-lift { transition: transform .15s; }
.hover-lift:hover { transform: translateX(4px); }
.picker-popup {
  position: absolute;
  bottom: calc(100% + 8px);
  left: 0;
  z-index: 1000;
}
</style>
