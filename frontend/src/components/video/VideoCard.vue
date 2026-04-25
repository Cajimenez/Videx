<template>
  <div class="video-card" @click="$emit('watch', video)">
    <div class="video-thumbnail">
      <img v-if="video.thumbnailPath" :src="video.thumbnailPath" :alt="video.title" />
      <div v-else class="video-thumbnail-placeholder">
        <i class="bi bi-camera-video"></i>
      </div>
      <div class="play-overlay">
        <i class="bi bi-play-fill"></i>
      </div>
      <span class="badge position-absolute top-0 end-0 m-2 bg-dark bg-opacity-75">
        {{ formatDuration(video.durationSeconds) }}
      </span>
    </div>
    <div class="p-3">
      <h6 class="fw-semibold mb-1 text-truncate">{{ video.title }}</h6>
      <p class="text-muted small mb-1">
        <i class="bi bi-building me-1"></i>{{ video.businessName }}
      </p>
      <p class="text-muted small mb-2" v-if="video.storeLocationName">
        <i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}, {{ video.city }}
      </p>
      <div class="d-flex justify-content-between align-items-center">
        <small class="text-muted">
          <i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}
        </small>
        <small class="text-muted">
          <i class="bi bi-eye me-1"></i>{{ video.viewCount.toLocaleString() }}
        </small>
      </div>
    </div>
  </div>
</template>

<script setup>
import dayjs from 'dayjs'

defineProps({ video: Object })
defineEmits(['watch'])

function formatDuration(seconds) {
  const m = Math.floor(seconds / 60)
  const s = seconds % 60
  return `${m}:${String(s).padStart(2, '0')}`
}

function formatDate(date) {
  return dayjs(date).format('MMM D, YYYY')
}
</script>
