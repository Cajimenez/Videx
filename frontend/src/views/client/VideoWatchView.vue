<template>
  <div v-if="video" class="container py-4">
    <div class="row g-4">
      <!-- Main player column -->
      <div class="col-lg-8">
        <!-- Video player -->
        <div class="bg-black rounded-3 mb-3" style="aspect-ratio:16/9">
          <video v-if="streamUrl" :src="streamUrl" controls class="w-100 h-100 rounded-3" autoplay></video>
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
            <div class="comment-avatar">{{ userInitials }}</div>
            <div class="flex-grow-1">
              <div class="input-group">
                <input type="text" class="form-control" v-model="newComment"
                  :placeholder="$t('comment.placeholder')"
                  @keyup.enter="postComment"
                  maxlength="1000" />
                <button class="btn btn-videx-primary" @click="postComment" :disabled="!newComment.trim() || posting">
                  <span v-if="posting" class="spinner-border spinner-border-sm"></span>
                  <i v-else class="bi bi-send-fill"></i>
                </button>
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
              <div class="comment-avatar flex-shrink-0">{{ c.userFullName?.[0] || '?' }}</div>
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
                <p class="mb-0 small">{{ c.content }}</p>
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
import dayjs from 'dayjs'
import relativeTime from 'dayjs/plugin/relativeTime'

dayjs.extend(relativeTime)

const route = useRoute()
const auth = useAuthStore()

const video = ref(null)
const streamUrl = ref(null)
const relatedVideos = ref([])
const comments = ref([])
const loadingComments = ref(false)
const newComment = ref('')
const posting = ref(false)
const commentError = ref('')
const downloading = ref(false)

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
  return dayjs(date).format('MMM D, YYYY HH:mm')
}

function fromNow(date) {
  return dayjs(date).fromNow()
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
</style>
