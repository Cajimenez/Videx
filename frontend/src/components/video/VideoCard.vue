<template>
  <div class="video-card" @click="$emit('watch', video)">
    <!-- Thumbnail -->
    <div class="video-thumbnail">
      <img v-if="video.thumbnailPath" :src="getMediaUrl(video.thumbnailPath)" :alt="video.title" />
      <div v-else class="video-thumbnail-placeholder">
        <i class="bi bi-camera-video"></i>
      </div>
      <div class="play-overlay">
        <div class="play-btn"><i class="bi bi-play-fill"></i></div>
      </div>
      <span class="badge position-absolute top-0 end-0 m-2 bg-dark bg-opacity-75 rounded-pill">
        {{ formatDuration(video.durationSeconds) }}
      </span>
    </div>

    <!-- Info -->
    <div class="p-3">
      <h6 class="fw-bold mb-1 text-truncate" :title="video.title">{{ video.title }}</h6>

      <div class="d-flex align-items-center gap-2 mb-1">
        <div class="biz-avatar-sm">{{ video.businessName?.[0] || '?' }}</div>
        <span class="small text-muted text-truncate">{{ video.businessName }}</span>
      </div>

      <p class="text-muted small mb-2 text-truncate" v-if="video.storeLocationName">
        <i class="bi bi-geo-alt me-1"></i>{{ video.storeLocationName }}<span v-if="video.city">, {{ video.city }}</span>
      </p>

      <div class="d-flex justify-content-between align-items-center">
        <small class="text-muted">
          <i class="bi bi-calendar3 me-1"></i>{{ formatDate(video.recordedAt) }}
        </small>
        <small class="text-muted d-flex align-items-center gap-1">
          <i class="bi bi-eye"></i>{{ formatViews(video.viewCount) }}
        </small>
      </div>
    </div>
  </div>
</template>

<script setup>
import dayjs from 'dayjs'
import relativeTime from 'dayjs/plugin/relativeTime'
import { getMediaUrl } from '@/utils/media'

dayjs.extend(relativeTime)

defineProps({ video: Object })
defineEmits(['watch'])

function formatDuration(seconds) {
  if (!seconds) return '0:00'
  const m = Math.floor(seconds / 60)
  const s = seconds % 60
  return `${m}:${String(s).padStart(2, '0')}`
}

function formatDate(date) {
  return dayjs(date).fromNow()
}

function formatViews(count) {
  if (count >= 1_000_000) return `${(count / 1_000_000).toFixed(1)}M`
  if (count >= 1_000) return `${(count / 1_000).toFixed(1)}K`
  return String(count)
}
</script>

<style scoped>
.video-card {
  cursor: pointer;
  border-radius: 12px;
  overflow: hidden;
  background: #fff;
  box-shadow: 0 1px 4px rgba(0,0,0,.08);
  transition: transform .15s ease, box-shadow .15s ease;
}
.video-card:hover {
  transform: translateY(-3px);
  box-shadow: 0 6px 20px rgba(0,0,0,.14);
}
.video-thumbnail {
  position: relative;
  aspect-ratio: 16/9;
  background: #1a1a2e;
  overflow: hidden;
}
.video-thumbnail img {
  width: 100%; height: 100%;
  object-fit: cover;
  transition: transform .3s ease;
}
.video-card:hover .video-thumbnail img { transform: scale(1.05); }
.video-thumbnail-placeholder {
  width: 100%; height: 100%;
  display: flex; align-items: center; justify-content: center;
  font-size: 2rem; color: #6c757d;
  background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);
}
.video-thumbnail-placeholder i { color: rgba(255,255,255,.3); }
.play-overlay {
  position: absolute; inset: 0;
  display: flex; align-items: center; justify-content: center;
  background: rgba(0,0,0,.25);
  opacity: 0; transition: opacity .2s ease;
}
.video-card:hover .play-overlay { opacity: 1; }
.play-btn {
  width: 48px; height: 48px;
  background: rgba(255,255,255,.9);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 1.2rem;
  color: #7c3aed;
  transform: scale(.8); transition: transform .2s ease;
}
.video-card:hover .play-btn { transform: scale(1); }
.biz-avatar-sm {
  width: 20px; height: 20px;
  background: var(--videx-gradient);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: .6rem; font-weight: 700; color: #fff;
  flex-shrink: 0;
}
</style>
