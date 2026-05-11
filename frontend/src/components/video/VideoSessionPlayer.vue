<template>
  <div class="session-player">

    <!-- Loading all stream URLs -->
    <div v-if="loading" class="ratio ratio-16x9 bg-black rounded d-flex align-items-center justify-content-center">
      <div class="text-center">
        <div class="spinner-border text-light mb-2"></div>
        <p class="text-muted small mb-0">Preparing session…</p>
      </div>
    </div>

    <!-- Error -->
    <div v-else-if="error" class="ratio ratio-16x9 bg-black rounded d-flex align-items-center justify-content-center">
      <div class="text-center px-4">
        <i class="bi bi-exclamation-triangle text-warning display-4 d-block mb-2"></i>
        <p class="text-white small">{{ error }}</p>
      </div>
    </div>

    <!-- Player -->
    <template v-else>
      <HlsVideoPlayer
        :src="currentUrl"
        :autoplay="true"
        :controls="true"
        class="w-100 rounded"
        style="max-height:55vh;"
        @ended="onSegmentEnded"
        @error="onPlayerError"
      />

      <!-- Segment controls (only shown when session has > 1 segment) -->
      <div v-if="videoIds.length > 1" class="segment-controls mt-2 d-flex align-items-center gap-3 px-1">

        <!-- Prev / Next -->
        <button class="btn btn-sm seg-btn" @click="goTo(currentIndex - 1)" :disabled="currentIndex === 0"
          title="Previous segment">
          <i class="bi bi-skip-backward-fill"></i>
        </button>
        <button class="btn btn-sm seg-btn" @click="goTo(currentIndex + 1)" :disabled="currentIndex === videoIds.length - 1"
          title="Next segment">
          <i class="bi bi-skip-forward-fill"></i>
        </button>

        <!-- Segment dots / timeline -->
        <div class="d-flex gap-1 align-items-center flex-grow-1">
          <div
            v-for="(_, i) in videoIds"
            :key="i"
            class="seg-dot"
            :class="{ active: i === currentIndex, done: i < currentIndex }"
            @click="goTo(i)"
            :title="`Segment ${i + 1}`"
          ></div>
        </div>

        <!-- Counter -->
        <span class="text-muted small flex-shrink-0">
          {{ currentIndex + 1 }} / {{ videoIds.length }}
        </span>

        <!-- Total duration -->
        <span v-if="totalDurationSeconds" class="text-muted small flex-shrink-0">
          <i class="bi bi-clock me-1"></i>{{ formatDuration(totalDurationSeconds) }}
        </span>

      </div>
    </template>

  </div>
</template>

<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import HlsVideoPlayer from './HlsVideoPlayer.vue'
import { videoApi } from '@/api/videos'

const props = defineProps({
  videoIds:             { type: Array,  required: true },  // Ordered list of video UUIDs
  totalDurationSeconds: { type: Number, default: 0 },
})

const loading      = ref(true)
const error        = ref(null)
const currentIndex = ref(0)
const streamUrls   = ref([])

const currentUrl = computed(() => streamUrls.value[currentIndex.value] ?? null)

// Build all stream URLs upfront (synchronous — just string construction, no API call)
onMounted(() => {
  try {
    streamUrls.value = props.videoIds.map(id => videoApi.streamProxyUrl(id))
    loading.value = false
  } catch (e) {
    error.value = 'Failed to prepare video session.'
    loading.value = false
  }
})

// Reset when videoIds change (new session opened)
watch(() => props.videoIds, () => {
  currentIndex.value = 0
  error.value = null
  loading.value = true
  try {
    streamUrls.value = props.videoIds.map(id => videoApi.streamProxyUrl(id))
    loading.value = false
  } catch (e) {
    error.value = 'Failed to prepare video session.'
    loading.value = false
  }
})

function onSegmentEnded() {
  if (currentIndex.value < props.videoIds.length - 1) {
    currentIndex.value++
    // HlsVideoPlayer will re-mount due to :src change and autoplay=true
  }
}

function goTo(idx) {
  if (idx >= 0 && idx < props.videoIds.length) {
    currentIndex.value = idx
  }
}

function onPlayerError(msg) {
  // If a segment fails, try to skip to next instead of halting the whole session
  if (currentIndex.value < props.videoIds.length - 1) {
    currentIndex.value++
  } else {
    error.value = typeof msg === 'string' ? msg : 'Playback error.'
  }
}

function formatDuration(secs) {
  if (!secs) return ''
  const h = Math.floor(secs / 3600)
  const m = Math.floor((secs % 3600) / 60)
  if (h > 0) return `${h}h ${m}m`
  return `${m}m`
}
</script>

<style scoped>
.seg-btn {
  background: var(--bg3);
  border: 1px solid var(--border2);
  color: var(--muted);
  padding: 2px 8px;
}
.seg-btn:hover:not(:disabled) { color: var(--gold); border-color: var(--gold); }
.seg-btn:disabled { opacity: .35; }

.seg-dot {
  width: 8px; height: 8px;
  border-radius: 50%;
  background: var(--border2);
  cursor: pointer;
  flex-shrink: 0;
  transition: background .15s, transform .15s;
}
.seg-dot.done    { background: var(--purple2); opacity: .5; }
.seg-dot.active  { background: var(--gold); transform: scale(1.4); }
.seg-dot:hover   { background: var(--muted); }
</style>
