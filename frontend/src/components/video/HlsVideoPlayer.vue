<template>
  <video
    ref="videoEl"
    v-bind="$attrs"
    :controls="props.controls"
    :autoplay="props.autoplay"
    :muted="props.muted"
    playsinline
    :class="props.class"
    :style="props.style"
    @error="onNativeError"
    @ended="emit('ended')"
  >
    <slot>Your browser does not support video playback.</slot>
  </video>
</template>

<script setup>
/**
 * HlsVideoPlayer
 * --------------
 * Wraps <video> with HLS.js support.
 *
 * - If src ends in .m3u8  → use HLS.js (or native HLS on Safari)
 * - Otherwise              → set src directly on the <video> element
 *
 * Props:
 *   src      {String}  — stream URL (.m3u8 or direct video)
 *   autoplay {Boolean} — autoplay (default true)
 *   controls {Boolean} — show controls (default true)
 *   class    {String}  — CSS classes forwarded to <video>
 *   style    {String}  — inline styles forwarded to <video>
 *
 * Emits:
 *   error(message) — fired on any playback / HLS error
 */

import { ref, watch, onMounted, onBeforeUnmount } from 'vue'

// Dynamic import — hls.js is only loaded when first needed (~300 kB saved from initial bundle)
let HlsLib = null
async function getHls() {
  if (!HlsLib) {
    const mod = await import('hls.js')
    HlsLib = mod.default
  }
  return HlsLib
}

const props = defineProps({
  src:      { type: String,  default: null },
  autoplay: { type: Boolean, default: false },
  controls: { type: Boolean, default: true },
  muted:    { type: Boolean, default: false },
  class:    { type: String,  default: '' },
  style:    { type: [String, Object], default: '' },
})

const emit = defineEmits(['error', 'ended'])

const videoEl = ref(null)
let hls = null

// ── helpers ──────────────────────────────────────────────────────────────────

function isHls(url) {
  if (!url) return false
  // strip query string before checking extension
  return url.split('?')[0].toLowerCase().endsWith('.m3u8')
}

function destroyHls() {
  if (hls) {
    hls.destroy()
    hls = null
  }
}

async function attachSrc(url) {
  const video = videoEl.value
  if (!video) return

  destroyHls()

  if (!url) {
    video.src = ''
    return
  }

  if (isHls(url)) {
    const Hls = await getHls()

    if (Hls.isSupported()) {
      // Use HLS.js (Chrome, Firefox, Edge, etc.)
      hls = new Hls({
        enableWorker: true,
        startPosition: 0,      // always start from the beginning for VOD segments
        maxBufferLength: 60,   // buffer up to 60 s ahead — ensures preload is ready
      })
      hls.loadSource(url)
      hls.attachMedia(video)

      hls.on(Hls.Events.MANIFEST_PARSED, () => {
        if (props.autoplay) video.play().catch(() => {})
      })

      hls.on(Hls.Events.ERROR, (_event, data) => {
        if (data.fatal) {
          switch (data.type) {
            case Hls.ErrorTypes.NETWORK_ERROR:
              hls.startLoad()
              break
            case Hls.ErrorTypes.MEDIA_ERROR:
              hls.recoverMediaError()
              break
            default:
              destroyHls()
              emit('error', 'HLS playback error.')
          }
        }
      })
    } else if (video.canPlayType('application/vnd.apple.mpegurl')) {
      // Native HLS — Safari / iOS
      video.src = url
      if (props.autoplay) video.play().catch(() => {})
    } else {
      emit('error', 'Your browser does not support HLS playback.')
    }
  } else {
    // Regular video file (MP4, WebM, etc.)
    video.src = url
    video.load()
    if (props.autoplay) {
      video.addEventListener('canplay', () => {
        video.play().catch(() => {})
      }, { once: true })
    }
  }
}

// ── lifecycle ────────────────────────────────────────────────────────────────

onMounted(() => {
  attachSrc(props.src)
})

watch(() => props.src, (newSrc) => {
  attachSrc(newSrc)
})

onBeforeUnmount(() => {
  destroyHls()
})

// ── expose internal video element so parents can seek ────────────────────────
defineExpose({ videoEl })

// ── error from native <video> tag ────────────────────────────────────────────

function onNativeError() {
  const code = videoEl.value?.error?.code
  // MEDIA_ERR_SRC_NOT_SUPPORTED (4) or MEDIA_ERR_DECODE (3) usually mean
  // the codec is unsupported in this browser.
  if (code === 3 || code === 4) {
    emit('error', 'This video cannot be played in your browser (unsupported format). It may still be loading — please wait a moment and try again.')
  } else {
    emit('error', 'Failed to load video.')
  }
}
</script>
