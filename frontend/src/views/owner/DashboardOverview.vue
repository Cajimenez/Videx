<template>
  <div>
    <h4 class="fw-bold mb-4" style="color:#fff;">
      {{ $t('dashboard.welcomeBack') }}, {{ auth.user?.firstName }}
      <span class="text-muted fs-6 fw-normal ms-2">{{ greeting }}</span>
    </h4>

    <!-- Stat cards -->
    <div class="row g-4 mb-4">
      <div class="col-6 col-lg-3" v-for="s in stats" :key="s.labelKey">
        <div class="stat-card">
          <div class="d-flex justify-content-between align-items-start mb-3">
            <div class="stat-value">{{ s.value }}</div>
            <div class="stat-icon" :style="{ background: s.bg }">
              <i :class="s.icon" :style="{ color: s.color }"></i>
            </div>
          </div>
          <div class="text-muted small">{{ $t(s.labelKey) }}</div>
        </div>
      </div>
    </div>

    <!-- Quick actions -->
    <div class="row g-3 mb-4">
      <div class="col-12">
        <h6 class="fw-bold text-muted text-uppercase mb-3" style="font-size:.75rem;letter-spacing:.08em;">
          {{ $t('dashboard.quickActions') }}
        </h6>
      </div>
      <div class="col-6 col-md-3" v-for="action in quickActions" :key="action.labelKey">
        <RouterLink :to="action.to" class="text-decoration-none">
          <div class="videx-card p-3 text-center h-100">
            <i :class="action.icon" class="fs-2 mb-2" :style="{ color: action.color }"></i>
            <p class="small fw-semibold mb-0" style="color:var(--text);">{{ $t(action.labelKey) }}</p>
          </div>
        </RouterLink>
      </div>
    </div>

    <!-- No business alert -->
    <div class="alert alert-info d-flex align-items-center gap-3" v-if="!hasBusiness">
      <i class="bi bi-info-circle-fill fs-4"></i>
      <div>
        <strong>{{ $t('dashboard.setupProfile') }}</strong> {{ $t('dashboard.noBusinessAlert') }}
        <RouterLink to="/dashboard/profile" class="ms-2 fw-semibold">{{ $t('dashboard.getStarted') }}</RouterLink>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useBusinessStore } from '@/stores/business'
import { useVideoStore } from '@/stores/video'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'

const auth = useAuthStore()
const bizStore = useBusinessStore()
const videoStore = useVideoStore()
const { myBusiness } = storeToRefs(bizStore)
const { videos } = storeToRefs(videoStore)
const { t } = useI18n()

const hasBusiness = computed(() => !!myBusiness.value)
const greeting = computed(() => {
  const h = new Date().getHours()
  if (h < 12) return t('dashboard.goodMorning')
  if (h < 18) return t('dashboard.goodAfternoon')
  return t('dashboard.goodEvening')
})

const totalViews = computed(() => videos.value.reduce((sum, v) => sum + (v.viewCount || 0), 0))

const stats = computed(() => [
  { labelKey: 'dashboard.stats.locations', value: myBusiness.value?.locationCount ?? 0, icon: 'bi bi-geo-alt-fill', bg: 'rgba(124,58,237,.12)', color: 'var(--purple2)' },
  { labelKey: 'dashboard.stats.totalVideos', value: myBusiness.value?.videoCount ?? 0, icon: 'bi bi-camera-video-fill', bg: 'rgba(240,165,0,.12)', color: 'var(--gold)' },
  { labelKey: 'dashboard.stats.totalViews', value: totalViews.value, icon: 'bi bi-eye-fill', bg: 'rgba(52,211,153,.12)', color: '#34d399' },
  { labelKey: 'dashboard.stats.subscription', value: t('dashboard.active'), icon: 'bi bi-credit-card-fill', bg: 'rgba(56,189,248,.12)', color: '#38bdf8' }
])

const quickActions = [
  { labelKey: 'dashboard.actions.uploadVideo', to: '/dashboard/videos', icon: 'bi bi-cloud-upload', color: 'var(--purple2)' },
  { labelKey: 'dashboard.actions.addLocation', to: '/dashboard/locations', icon: 'bi bi-geo-alt', color: 'var(--gold)' },
  { labelKey: 'dashboard.actions.editProfile', to: '/dashboard/profile', icon: 'bi bi-pencil-square', color: '#34d399' },
  { labelKey: 'dashboard.actions.subscription', to: '/dashboard/subscription', icon: 'bi bi-credit-card', color: '#38bdf8' }
]

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) {
    await videoStore.fetchByBusiness(myBusiness.value.id)
  }
})
</script>
