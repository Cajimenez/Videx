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
      <h6 class="fw-bold mb-1 text-truncate" :title="video.title" style="color:#fff;">{{ video.title }}</h6>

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
import { fromNow } from '@/utils/dateUtils'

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
  return fromNow(date)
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
  border-radius: var(--radius);
  overflow: hidden;
  background: var(--bg2);
  border: 1px solid var(--border);
  transition: transform .25s ease, border-color .25s ease, box-shadow .25s ease;
}
.video-card:hover {
  transform: translateY(-6px);
  border-color: rgba(240,165,0,.3);
  box-shadow: 0 20px 60px rgba(0,0,0,.5);
}
.video-thumbnail {
  position: relative;
  aspect-ratio: 16/9;
  background: var(--bg3);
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
  background: linear-gradient(135deg, var(--bg3) 0%, var(--bg4) 100%);
}
.video-thumbnail-placeholder i { font-size: 2rem; color: var(--border2); }
.play-overlay {
  position: absolute; inset: 0;
  display: flex; align-items: center; justify-content: center;
  background: rgba(0,0,0,.45);
  opacity: 0; transition: opacity .2s ease;
}
.video-card:hover .play-overlay { opacity: 1; }
.play-btn {
  width: 52px; height: 52px;
  background: var(--gold);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 1.25rem;
  color: #000;
  transform: scale(.85); transition: transform .2s ease;
  box-shadow: 0 6px 20px var(--gold-glow);
}
.video-card:hover .play-btn { transform: scale(1); }
.biz-avatar-sm {
  width: 22px; height: 22px;
  background: var(--videx-gradient);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: .6rem; font-weight: 700; color: #fff;
  flex-shrink: 0;
}
</style>
