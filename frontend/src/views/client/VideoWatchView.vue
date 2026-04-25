<template>
  <div class="container py-4" v-if="video">
    <div class="row g-4">
      <div class="col-lg-8">
        <div class="bg-black rounded-3 mb-3" style="aspect-ratio: 16/9;">
          <video v-if="streamUrl" :src="streamUrl" controls class="w-100 h-100 rounded-3" autoplay></video>
          <div v-else class="w-100 h-100 d-flex align-items-center justify-content-center">
            <div class="spinner-border text-light"></div>
          </div>
        </div>

        <h4 class="fw-bold">{{ video.title }}</h4>
        <div class="d-flex gap-3 flex-wrap text-muted small mb-3">
          <span><i class="bi bi-building me-1"></i>{{ video.businessName }}</span>
          <span v-if="video.storeLocationName"><i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}</span>
          <span><i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}</span>
          <span><i class="bi bi-eye me-1"></i>{{ video.viewCount.toLocaleString() }}</span>
        </div>
        <p class="text-muted" v-if="video.description">{{ video.description }}</p>
      </div>

      <div class="col-lg-4">
        <h6 class="fw-bold mb-3">{{ $t('video.moreFrom') }} {{ video.businessName }}</h6>
        <div class="d-flex flex-column gap-2">
          <RouterLink :to="`/videos/${v.id}/watch`" v-for="v in relatedVideos" :key="v.id"
            class="text-decoration-none text-dark">
            <div class="videx-card p-2 d-flex gap-2 align-items-center">
              <div class="flex-shrink-0 rounded-2 overflow-hidden bg-dark d-flex align-items-center justify-content-center"
                style="width:90px;height:54px;">
                <i class="bi bi-camera-video text-white"></i>
              </div>
              <div class="min-w-0">
                <p class="small fw-semibold mb-0 text-truncate">{{ v.title }}</p>
                <small class="text-muted">{{ formatDate(v.recordedAt) }}</small>
              </div>
            </div>
          </RouterLink>
        </div>
      </div>
    </div>
  </div>
  <div v-else class="text-center py-5">
    <div class="spinner-border text-primary"></div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { videoApi } from '@/api/videos'
import dayjs from 'dayjs'

const route = useRoute()
const video = ref(null)
const streamUrl = ref(null)
const relatedVideos = ref([])

onMounted(async () => {
  try {
    const { data } = await videoApi.getById(route.params.id)
    video.value = data
    const urlResp = await videoApi.getStreamUrl(route.params.id)
    streamUrl.value = urlResp.data.url
    const related = await videoApi.getByBusiness(data.businessId)
    relatedVideos.value = related.data.filter(v => v.id !== data.id).slice(0, 5)
  } catch (e) {
    console.error(e)
  }
})

function formatDate(date) {
  return dayjs(date).format('MMM D, YYYY HH:mm')
}
</script>
