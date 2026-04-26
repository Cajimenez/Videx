<template>
  <div class="container-fluid px-4 py-4">
    <div class="d-flex justify-content-between align-items-center mb-4">
      <div>
        <h2 class="fw-bold mb-1" style="color:#fff;">{{ $t('video.browseVideos') }}</h2>
        <p class="text-muted small mb-0">{{ pagination.totalCount || 0 }} {{ $t('video.available') }}</p>
      </div>
    </div>

    <VideoFilterBar @filter="handleFilter" />

    <div v-if="videoStore.loading" class="text-center py-5">
      <div class="spinner-border text-primary"></div>
      <p class="mt-3 text-muted">{{ $t('video.loadingVideos') }}</p>
    </div>
    <div v-else-if="videoStore.videos.length === 0" class="text-center py-5">
      <i class="bi bi-camera-video-off display-4 text-muted"></i>
      <p class="mt-3 text-muted">{{ $t('video.noVideosFilter') }}</p>
    </div>
    <div v-else>
      <div class="row g-4">
        <div class="col-6 col-md-4 col-lg-3" v-for="video in videoStore.videos" :key="video.id">
          <VideoCard :video="video" @watch="watchVideo" />
        </div>
      </div>

      <div class="d-flex justify-content-center mt-5" v-if="pagination.totalPages > 1">
        <nav>
          <ul class="pagination">
            <li class="page-item" :class="{ disabled: !pagination.hasPreviousPage }">
              <button class="page-link" @click="changePage(currentPage - 1)">
                <i class="bi bi-chevron-left"></i>
              </button>
            </li>
            <li class="page-item" v-for="p in visiblePages" :key="p"
              :class="{ active: p === currentPage }">
              <button class="page-link" @click="changePage(p)">{{ p }}</button>
            </li>
            <li class="page-item" :class="{ disabled: !pagination.hasNextPage }">
              <button class="page-link" @click="changePage(currentPage + 1)">
                <i class="bi bi-chevron-right"></i>
              </button>
            </li>
          </ul>
        </nav>
      </div>
    </div>

    <VideoPlayerModal :video="selectedVideo" />
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useVideoStore } from '@/stores/video'
import VideoCard from '@/components/video/VideoCard.vue'
import VideoFilterBar from '@/components/filters/VideoFilterBar.vue'
import VideoPlayerModal from '@/components/video/VideoPlayerModal.vue'

const videoStore = useVideoStore()
const selectedVideo = ref(null)
const currentPage = ref(1)
const activeFilters = ref({})

const pagination = computed(() => videoStore.pagination)
const visiblePages = computed(() => {
  const total = pagination.value.totalPages || 1
  const cur = currentPage.value
  const pages = []
  for (let i = Math.max(1, cur - 2); i <= Math.min(total, cur + 2); i++) pages.push(i)
  return pages
})

onMounted(() => loadVideos())

async function loadVideos() {
  await videoStore.fetchFiltered({ ...activeFilters.value, pageNumber: currentPage.value, pageSize: 12 })
}

function handleFilter(filters) {
  activeFilters.value = filters
  currentPage.value = 1
  loadVideos()
}

function changePage(page) {
  currentPage.value = page
  loadVideos()
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function watchVideo(video) {
  // Always create a new object (with a fresh timestamp) so the watcher fires
  // even when the same video is clicked twice in a row
  selectedVideo.value = { ...video, _ts: Date.now() }
}
</script>
