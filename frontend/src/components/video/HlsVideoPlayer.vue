<template>
  <video
    ref="videoEl"
    v-bind="$attrs"
    :controls="props.controls"
    :autoplay="props.autoplay"
    playsinline
    disablepictureinpicture
    disableremoteplayback
    x-webkit-airplay="deny"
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
 * Props:
 *   src         {String}  — stream URL (.m3u8 or direct video)
 *   autoplay    {Boolean} — autoplay on initial load (default false)
 *   controls    {Boolean} — show native controls (default true)
 *   playTrigger {Number}  — increment to trigger play from outside.
 *                           The watcher uses flush:'post' so it fires
 *                           AFTER Vue finishes all DOM updates — safe
 *                           to call play() here with no reactive races.
 *   class       {String}  — CSS classes forwarded to <video>
 *   style       {String}  — inline styles forwarded to <video>
 *
 * Emits:
 *   error(message) — fired on any playback / HLS error
 *   ended          — fired when the video reaches the end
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
  src:         { type: String,  default: null },
  autoplay:    { type: Boolean, default: false },
  controls:    { type: Boolean, default: true },
  playTrigger: { type: Number,  default: 0 },   // increment to trigger play
  class:       { type: String,  default: '' },
  style:       { type: [String, Object], default: '' },
})

const emit = defineEmits(['error', 'ended'])

const videoEl = ref(null)
let hls = null

// ── helpers ──────────────────────────────────────────────────────────────────

function isHls(url) {
  if (!url) return false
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
      hls = new Hls({
        enableWorker:   true,
        startPosition:  0,    // always start from the beginning for VOD segments
        maxBufferLength: 60,  // buffer up to 60 s ahead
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

// ── playTrigger — the reliable way to start playback from the parent ─────────
//
// flush: 'post' means this watcher runs AFTER Vue has finished updating the
// DOM for this render cycle.  Calling play() here is safe: no pending Vue
// patch can interrupt the play() Promise or reset video attributes.
//
// Muted-first strategy: Chrome always allows muted autoplay regardless of
// user-gesture policy.  We unmute inside .then() once playback is confirmed.
watch(() => props.playTrigger, (val) => {
  if (!val) return          // skip the initial 0
  const v = videoEl.value
  if (!v) return

  v.muted  = true
  v.volume = 0
  v.play()
    .then(() => {
      v.muted  = false
      v.volume = 1
    })
    .catch((err) => {
      // AbortError can still happen in rare timing cases — retry after one frame
      if (err?.name === 'AbortError') {
        requestAnimationFrame(() => {
          v.muted = true
          v.play()
            .then(() => { v.muted = false; v.volume = 1 })
            .catch(() => {})
        })
      }
    })
}, { flush: 'post' })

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

// ── expose internal video element so parents can seek / silence ──────────────
defineExpose({ videoEl })

// ── error from native <video> tag ────────────────────────────────────────────

function onNativeError() {
  const code = videoEl.value?.error?.code
  if (code === 3 || code === 4) {
    emit('error', 'This video cannot be played in your browser (unsupported format). It may still be loading — please wait a moment and try again.')
  } else {
    emit('error', 'Failed to load video.')
  }
}
</script>

<style>
/* Hide remote-playback / AirPlay / cast buttons across all webkit browsers */
video::-webkit-media-controls-wireless-playback-button,
video::-webkit-media-controls-wireless-playback-button-placeholder,
video::-webkit-media-controls-fullscreen-button,
video::-webkit-media-controls-picture-in-picture-button,
video::-webkit-media-controls-overflow-button {
  display: none !important;
}
</style>
