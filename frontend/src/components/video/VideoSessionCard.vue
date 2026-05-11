<template>
  <div class="videx-card overflow-hidden h-100 session-card" @click="$emit('watch', session)" style="cursor:pointer;">

    <!-- Thumbnail area -->
    <div class="video-thumbnail position-relative">
      <div class="video-thumbnail-placeholder">
        <i class="bi bi-camera-video"></i>
      </div>

      <!-- Multi-segment badge -->
      <span v-if="session.segmentCount > 1"
        class="badge position-absolute top-0 start-0 m-2 rounded-pill"
        style="background:rgba(108,99,255,.85);color:#fff;font-size:.7rem;">
        <i class="bi bi-collection-play-fill me-1"></i>{{ session.segmentCount }} segs
      </span>

      <!-- Duration badge -->
      <span class="badge position-absolute top-0 end-0 m-2 rounded-pill"
        style="background:rgba(0,0,0,.65);color:#fff;font-size:.7rem;">
        {{ formatDuration(session.totalDurationSeconds) }}
      </span>

      <!-- Play overlay -->
      <div class="play-overlay d-flex align-items-center justify-content-center">
        <div class="play-btn"><i class="bi bi-play-fill"></i></div>
      </div>
    </div>

    <!-- Info -->
    <div class="p-3">
      <!-- Zone / camera name -->
      <p class="fw-semibold small mb-1 text-truncate" style="color:#fff;" :title="session.zoneName || session.title">
        <i class="bi bi-camera-video me-1" style="color:var(--purple2);"></i>
        {{ session.zoneName || session.title }}
      </p>

      <!-- Business + location -->
      <p class="text-muted small mb-1 text-truncate">
        <i class="bi bi-building me-1"></i>{{ session.businessName }}
        <span v-if="session.storeLocationName">
          <i class="bi bi-geo-alt ms-2 me-1"></i>{{ session.storeLocationName }}
        </span>
      </p>

      <!-- Date -->
      <p class="text-muted small mb-2">
        <i class="bi bi-calendar3 me-1"></i>{{ formatDate(session.startTime) }}
      </p>

      <!-- Time range + views -->
      <div class="d-flex justify-content-between align-items-center">
        <span class="small fw-semibold" style="color:var(--gold);letter-spacing:.02em;">
          <i class="bi bi-clock me-1"></i>{{ timeRange }}
        </span>
        <small class="text-muted"><i class="bi bi-eye me-1"></i>{{ session.totalViewCount }}</small>
      </div>

      <!-- Timeline bar (multi-segment only) -->
      <div v-if="session.segmentCount > 1" class="timeline-bar mt-2">
        <div
          v-for="(_, i) in session.videoIds"
          :key="i"
          class="timeline-segment"
          :style="{ flex: segmentFlex(i) }"
        ></div>
      </div>
    </div>

  </div>
</template>

<script setup>
import { computed } from 'vue'
import dayjs from 'dayjs'

const props = defineProps({
  session: { type: Object, required: true }
})
defineEmits(['watch'])

const timeRange = computed(() => {
  const start = dayjs(props.session.startTime).format('HH:mm')
  const end   = dayjs(props.session.endTime).format('HH:mm')
  return start === end ? start : `${start} – ${end}`
})

function formatDate(dt) {
  return dayjs(dt).format('MMM D, YYYY')
}

function formatDuration(secs) {
  if (!secs) return ''
  const h = Math.floor(secs / 3600)
  const m = Math.floor((secs % 3600) / 60)
  const s = secs % 60
  if (h > 0) return `${h}h ${m}m`
  if (m > 0) return `${m}m ${s > 0 ? s + 's' : ''}`
  return `${s}s`
}

// For the timeline bar: each segment gets proportional width
function segmentFlex(idx) {
  // We don't have per-segment durations here — use equal widths as fallback
  return 1
}
</script>

<style scoped>
.session-card { transition: transform .15s, box-shadow .15s; }
.session-card:hover { transform: translateY(-3px); box-shadow: 0 8px 24px rgba(108,99,255,.2); }

.video-thumbnail { position: relative; aspect-ratio: 16/9; background: var(--bg3); overflow: hidden; }
.video-thumbnail-placeholder {
  width: 100%; height: 100%;
  display: flex; align-items: center; justify-content: center;
  color: var(--muted); font-size: 2rem;
}
.play-overlay {
  position: absolute; inset: 0;
  background: rgba(0,0,0,0);
  transition: background .2s;
}
.session-card:hover .play-overlay { background: rgba(0,0,0,.35); }
.play-btn {
  width: 48px; height: 48px;
  background: rgba(108,99,255,.9);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 1.4rem; color: #fff;
  opacity: 0; transform: scale(.8);
  transition: opacity .2s, transform .2s;
}
.session-card:hover .play-btn { opacity: 1; transform: scale(1); }

.timeline-bar {
  display: flex; gap: 2px; height: 3px; border-radius: 2px; overflow: hidden;
}
.timeline-segment {
  background: var(--purple2);
  opacity: .6;
  border-radius: 2px;
}
.timeline-bar .timeline-segment:first-child { opacity: 1; }
</style>
