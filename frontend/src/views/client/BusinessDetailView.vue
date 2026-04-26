<template>
  <div v-if="business" class="container py-5">
    <div class="videx-card p-4 mb-4">
      <div class="d-flex align-items-center gap-4 flex-wrap">
        <div class="biz-logo-lg flex-shrink-0">
          <img v-if="business.logoUrl" :src="getMediaUrl(business.logoUrl)" alt="logo"
            class="w-100 h-100 rounded-circle" style="object-fit:cover" />
          <i v-else class="bi bi-shop fs-1" style="color:var(--gold);"></i>
        </div>
        <div class="flex-grow-1">
          <h2 class="fw-bold mb-1" style="color:#fff;">{{ business.name }}</h2>
          <span class="badge bg-primary bg-opacity-10 rounded-pill mb-2">{{ business.category }}</span>
          <p class="text-muted mb-2">{{ business.description }}</p>
          <div class="d-flex gap-3 flex-wrap small text-muted">
            <span v-if="business.website"><i class="bi bi-globe me-1"></i>{{ business.website }}</span>
            <span v-if="business.phone"><i class="bi bi-telephone me-1"></i>{{ business.phone }}</span>
            <span><i class="bi bi-geo-alt me-1"></i>{{ business.locationCount }} {{ $t('business.locations') }}</span>
            <span><i class="bi bi-camera-video me-1"></i>{{ business.videoCount }} {{ $t('business.videos') }}</span>
          </div>
        </div>
      </div>
    </div>

    <h4 class="fw-bold mb-3" style="color:#fff;">{{ $t('business.latestVideos') }}</h4>
    <div class="row g-4" v-if="videos.length">
      <div class="col-6 col-md-4 col-lg-3" v-for="v in videos" :key="v.id">
        <VideoCard :video="v" @watch="watchVideo" />
      </div>
    </div>
    <div v-else class="text-center py-4 text-muted">
      <i class="bi bi-camera-video-off display-4"></i>
      <p class="mt-2">{{ $t('business.noVideosYet') }}</p>
    </div>

    <VideoPlayerModal :video="selectedVideo" />
  </div>
  <div v-else class="text-center py-5">
    <div class="spinner-border text-primary"></div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { businessApi } from '@/api/businesses'
import { videoApi } from '@/api/videos'
import VideoCard from '@/components/video/VideoCard.vue'
import VideoPlayerModal from '@/components/video/VideoPlayerModal.vue'
import { getMediaUrl } from '@/utils/media'

const route = useRoute()
const business = ref(null)
const videos = ref([])
const selectedVideo = ref(null)

onMounted(async () => {
  try {
    const [bizResp, vidResp] = await Promise.all([
      businessApi.getById(route.params.id),
      videoApi.getByBusiness(route.params.id)
    ])
    business.value = bizResp.data
    videos.value = vidResp.data
  } catch (e) {
    console.error(e)
  }
})

function watchVideo(video) {
  selectedVideo.value = { ...video }
}
</script>

<style scoped>
.biz-logo-lg {
  width: 100px; height: 100px;
  background: rgba(240,165,0,.1);
  border: 1px solid rgba(240,165,0,.2);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  overflow: hidden;
}
</style>
