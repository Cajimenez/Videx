<template>
  <div>
    <div class="d-flex justify-content-between align-items-center mb-4">
      <div>
        <h4 class="fw-bold mb-1" style="color:#fff;">{{ $t('video.myVideos') }}</h4>
        <p class="text-muted small mb-0">{{ videos.length }} video{{ videos.length !== 1 ? 's' : '' }}</p>
      </div>
      <div class="d-flex gap-2">
        <button class="btn btn-videx-primary" @click="showUpload = !showUpload" v-if="bizId && canUpload">
          <i class="bi bi-cloud-upload me-2"></i>{{ $t('video.uploadVideo') }}
        </button>
        <button
          v-if="bizId && videos.length > 0"
          class="btn"
          style="background:rgba(220,53,69,.1);border:1px solid rgba(220,53,69,.3);color:#f87171;"
          @click="deleteAllVideos"
          :disabled="deletingAll"
        >
          <span v-if="deletingAll" class="spinner-border spinner-border-sm me-2" style="width:.85rem;height:.85rem;"></span>
          <i v-else class="bi bi-trash me-2"></i>{{ $t('video.deleteAll') }}
        </button>
      </div>
    </div>

    <!-- Trial banner -->
    <div v-if="bizId && isTrialActive" class="alert d-flex align-items-center gap-2 mb-3"
      style="background:rgba(240,165,0,.1);border:1px solid rgba(240,165,0,.3);color:#f0a500;">
      <i class="bi bi-clock-history fs-5"></i>
      <div>
        <strong>Free trial active</strong> — {{ trialDaysLeft }} day{{ trialDaysLeft !== 1 ? 's' : '' }} remaining.
        <RouterLink to="/dashboard/subscription" class="fw-semibold ms-1" style="color:var(--gold);">Subscribe to keep access →</RouterLink>
      </div>
    </div>

    <div v-if="!bizId" class="alert alert-warning">
      {{ $t('location.createProfileFirst') }}
      <RouterLink to="/dashboard/profile" class="fw-semibold ms-1">{{ $t('dashboard.businessProfile') }}</RouterLink>
    </div>
    <div v-else-if="!canUpload" class="alert alert-warning d-flex align-items-center gap-2">
      <i class="bi bi-lock-fill fs-5"></i>
      <div>
        {{ $t('video.subscriptionRequired') }}
        <RouterLink to="/dashboard/subscription" class="fw-semibold ms-1">{{ $t('dashboard.subscription') }}</RouterLink>
      </div>
    </div>

    <!-- Upload form -->
    <div class="videx-card p-4 mb-4" v-if="showUpload && bizId">
      <h6 class="fw-bold mb-3" style="color:#fff;"><i class="bi bi-cloud-upload me-2" style="color:var(--purple2);"></i>{{ $t('video.uploadNew') }}</h6>

      <div class="alert alert-success" v-if="uploadSuccess">{{ $t('video.uploadSuccess') }}</div>
      <div class="alert alert-danger" v-if="uploadError">{{ uploadError }}</div>

      <form @submit.prevent="handleUpload">
        <div class="row g-3">
          <div class="col-12">
            <label class="form-label fw-semibold">{{ $t('video.fileRequired') }}</label>
            <input type="file" class="form-control" ref="fileInput" accept="video/*" required />
            <div class="form-text">{{ $t('video.fileHint') }}</div>
          </div>
          <div class="col-md-8">
            <label class="form-label fw-semibold">{{ $t('video.titleRequired') }}</label>
            <input type="text" class="form-control" v-model="uploadForm.title" required
              :placeholder="$t('video.titlePlaceholder')" />
          </div>
          <div class="col-md-2">
            <label class="form-label fw-semibold">{{ $t('video.location') }}</label>
            <select class="form-select" v-model="uploadForm.storeLocationId" @change="onLocationChange">
              <option value="">{{ $t('video.allLocations') }}</option>
              <option v-for="loc in locations" :key="loc.id" :value="loc.id">{{ loc.name }}</option>
            </select>
          </div>
          <div class="col-md-2">
            <label class="form-label fw-semibold">{{ $t('zone.zone') }}</label>
            <select class="form-select" v-model="uploadForm.zoneId" :disabled="!uploadForm.storeLocationId">
              <option value="">{{ $t('zone.selectZone') }}</option>
              <option v-for="z in availableZones" :key="z.id" :value="z.id">{{ z.name }}</option>
            </select>
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('video.recordedAtRequired') }}</label>
            <input type="datetime-local" class="form-control" v-model="uploadForm.recordedAt" required />
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('video.description') }}</label>
            <input type="text" class="form-control" v-model="uploadForm.description"
              :placeholder="$t('video.descriptionPlaceholder')" />
          </div>
        </div>
        <div class="mt-3">
          <div class="progress mb-2" v-if="uploading" style="height:6px;">
            <div class="progress-bar progress-bar-striped progress-bar-animated bg-primary" style="width:100%"></div>
          </div>
          <div class="d-flex gap-2">
            <button type="submit" class="btn btn-videx-primary px-4" :disabled="uploading">
              <span v-if="uploading" class="spinner-border spinner-border-sm me-2"></span>
              {{ uploading ? $t('video.uploading') : $t('video.upload') }}
            </button>
            <button type="button" class="btn btn-outline-secondary" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);" @click="showUpload = false">{{ $t('video.cancel') }}</button>
          </div>
        </div>
      </form>
    </div>

    <!-- Videos grid -->
    <div v-if="videoStore.loading" class="text-center py-4">
      <div class="spinner-border text-primary"></div>
    </div>
    <div v-else-if="videos.length === 0 && bizId" class="text-center py-5 text-muted">
      <i class="bi bi-camera-video display-3"></i>
      <p class="mt-3">{{ $t('video.noVideos') }}</p>
    </div>
    <div v-else class="row g-3">
      <div class="col-6 col-md-4 col-lg-3" v-for="v in videos" :key="v.id">
        <div class="videx-card overflow-hidden h-100">
          <div class="video-thumbnail">
            <div class="video-thumbnail-placeholder">
              <i class="bi bi-camera-video"></i>
            </div>
            <span class="badge position-absolute top-0 end-0 m-2 rounded-pill vid-status"
              :class="v.status === 1 ? 'vid-status--active' : 'vid-status--inactive'">
              {{ v.status === 1 ? $t('video.status.active') : $t('video.status.inactive') }}
            </span>
          </div>
          <div class="p-3">
            <p class="fw-semibold small mb-1 text-truncate" :title="v.title" style="color:#fff;">{{ v.title }}</p>
            <p class="text-muted small mb-1">
              <i class="bi bi-geo-alt me-1"></i>{{ v.storeLocationName || $t('video.allLocationsLabel') }}
              <span v-if="v.zoneName" class="ms-1"><i class="bi bi-camera-video me-1"></i>{{ v.zoneName }}</span>
            </p>
            <p class="text-muted small mb-2">
              <i class="bi bi-calendar3 me-1"></i>{{ formatDate(v.recordedAt) }}
            </p>
            <div class="d-flex justify-content-between align-items-center">
              <small class="text-muted"><i class="bi bi-eye me-1"></i>{{ v.viewCount }}</small>
              <div class="d-flex gap-1">
                <button class="btn btn-sm py-0 px-2"
                  style="background:rgba(240,165,0,.1);border:1px solid rgba(240,165,0,.2);color:var(--gold);"
                  @click="downloadVideo(v)" :disabled="downloadingId === v.id" :title="$t('video.download')">
                  <span v-if="downloadingId === v.id" class="spinner-border spinner-border-sm" style="width:.7rem;height:.7rem;"></span>
                  <i v-else class="bi bi-download"></i>
                </button>
                <button class="btn btn-sm btn-outline-danger py-0 px-2" style="background:rgba(220,53,69,.1);border:1px solid rgba(220,53,69,.2);color:#f87171;" @click="deleteVideo(v.id)">
                  <i class="bi bi-trash"></i>
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useBusinessStore } from '@/stores/business'
import { useVideoStore } from '@/stores/video'
import { locationApi } from '@/api/locations'
import { zoneApi } from '@/api/zones'
import { subscriptionApi } from '@/api/subscriptions'
import { videoApi } from '@/api/videos'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import dayjs from 'dayjs'
import { formatDate as formatDateUtil } from '@/utils/dateUtils'

const bizStore = useBusinessStore()
const videoStore = useVideoStore()
const { myBusiness } = storeToRefs(bizStore)
const { t } = useI18n()
const videos = computed(() => videoStore.videos)

const showUpload = ref(false)
const uploading = ref(false)
const uploadSuccess = ref(false)
const uploadError = ref('')
const fileInput = ref(null)
const locations = ref([])
const availableZones = ref([])
const bizId = ref(null)
const hasSubscription = ref(false)
const isTrialActive = ref(false)
const trialEndsAt = ref(null)
const trialDaysLeft = computed(() => {
  if (!trialEndsAt.value) return 0
  return Math.max(0, Math.ceil((new Date(trialEndsAt.value) - new Date()) / (1000 * 60 * 60 * 24)))
})
const canUpload = computed(() => hasSubscription.value || isTrialActive.value)

const uploadForm = reactive({ title: '', description: '', storeLocationId: '', zoneId: '', recordedAt: '' })

async function onLocationChange() {
  uploadForm.zoneId = ''
  availableZones.value = []
  if (uploadForm.storeLocationId) {
    try {
      const { data } = await zoneApi.getByLocation(uploadForm.storeLocationId)
      availableZones.value = data
    } catch { /* silent */ }
  }
}

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) {
    bizId.value = myBusiness.value.id
    isTrialActive.value = myBusiness.value.isTrialActive ?? false
    trialEndsAt.value = myBusiness.value.trialEndsAt ?? null
    await videoStore.fetchByBusiness(bizId.value)
    const { data } = await locationApi.getByBusiness(bizId.value)
    locations.value = data
    // Check subscription status
    try {
      const { data: subs } = await subscriptionApi.getMy()
      hasSubscription.value = subs.some(s => s.status === 0)
    } catch {
      hasSubscription.value = false
    }
  }
})

async function handleUpload() {
  const file = fileInput.value?.files[0]
  if (!file) return
  uploading.value = true
  uploadSuccess.value = false
  uploadError.value = ''
  try {
    const fd = new FormData()
    fd.append('file', file)
    fd.append('title', uploadForm.title)
    fd.append('description', uploadForm.description || '')
    fd.append('businessId', bizId.value)
    if (uploadForm.storeLocationId) fd.append('storeLocationId', uploadForm.storeLocationId)
    if (uploadForm.zoneId) fd.append('zoneId', uploadForm.zoneId)
    fd.append('recordedAt', new Date(uploadForm.recordedAt).toISOString())
    await videoStore.upload(fd)
    uploadSuccess.value = true
    showUpload.value = false
    await videoStore.fetchByBusiness(bizId.value)
    Object.keys(uploadForm).forEach(k => uploadForm[k] = '')
    if (fileInput.value) fileInput.value.value = ''
  } catch (e) {
    uploadError.value = e.response?.data?.errors?.[0] || e.response?.data?.error || t('video.uploadFailed')
  } finally {
    uploading.value = false
  }
}

const downloadingId = ref(null)

async function downloadVideo(v) {
  if (downloadingId.value) return
  downloadingId.value = v.id
  try {
    const { data } = await videoApi.getStreamUrl(v.id)
    const response = await fetch(data.url)
    const blob = await response.blob()
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = v.fileName || `${v.title}.mp4`
    document.body.appendChild(a)
    a.click()
    document.body.removeChild(a)
    URL.revokeObjectURL(url)
  } catch (e) {
    alert(t('video.downloadFailed') || 'Download failed.')
  } finally {
    downloadingId.value = null
  }
}

async function deleteVideo(id) {
  if (!confirm(t('video.confirmDelete'))) return
  try {
    await videoStore.remove(id)
  } catch (e) {
    alert(t('video.failedToDelete'))
  }
}

const deletingAll = ref(false)

async function deleteAllVideos() {
  const count = videos.value.length
  const plural = count !== 1 ? 's' : ''
  const msg = t('video.confirmDeleteAll', { count, plural })
  if (!confirm(msg)) return
  deletingAll.value = true
  try {
    await videoApi.deleteAllByBusiness(bizId.value)
    await videoStore.fetchByBusiness(bizId.value)
    alert(t('video.deleteAllSuccess', { count, plural }))
  } catch (e) {
    alert(t('video.failedToDeleteAll'))
  } finally {
    deletingAll.value = false
  }
}

function formatDate(date) {
  return formatDateUtil(date)
}
</script>

<style scoped>
.vid-status--active   { background: rgba(52,211,153,.2); color: #34d399; }
.vid-status--inactive { background: rgba(255,255,255,.1); color: var(--muted); }
</style>
