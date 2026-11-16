<template>
  <div class="container-fluid px-3 px-md-4 py-4">

    <div class="mb-4">
      <h2 class="fw-bold mb-1" style="color:#fff;">{{ $t('video.browseVideos') }}</h2>
    </div>

    <!-- ── Filter bar ─────────────────────────────────────────────────────── -->
    <div class="ocs-filters mb-3">

      <!-- Business -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('video.filters.businessLabel') }}</label>
        <select class="ocs-control" v-model="sel.businessId" @change="onBusinessChange"
          :disabled="loading.businesses">
          <option value="">{{ $t('video.filters.allBusinesses') }}</option>
          <option v-for="b in businesses" :key="b.id" :value="b.id">{{ b.name }}</option>
        </select>
      </div>

      <!-- Location -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('video.filters.locationLabel') }}</label>
        <select class="ocs-control" v-model="sel.locationId" @change="onLocationChange"
          :disabled="!sel.businessId || loading.locations">
          <option value="">{{ $t('video.filters.allLocations') }}</option>
          <option v-for="l in locations" :key="l.id" :value="l.id">{{ l.name }}</option>
        </select>
      </div>

      <!-- Zone / Camera -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('video.filters.zoneLabel') }}</label>
        <select class="ocs-control" v-model="sel.zoneId" @change="onZoneChange"
          :disabled="!sel.locationId || loading.zones">
          <option value="">{{ $t('zone.selectZone') }}</option>
          <option v-for="z in cameraZones" :key="z.id" :value="z.id">{{ z.name }}{{ z.description ? ` (${z.description})` : '' }}</option>
        </select>
      </div>

      <!-- Date (single picker — used as both from and to) -->
      <div class="ocs-field" style="cursor:pointer;" @click="openDatePicker">
        <label class="ocs-label" style="cursor:pointer;">{{ $t('video.filters.dateLabel') }}</label>
        <input ref="dateInputRef" type="date" class="ocs-control" v-model="sel.dateFrom"
          @change="onDateChange" :disabled="!sel.zoneId"
          :min="minDate"
          style="color-scheme:dark; cursor:pointer;" />
      </div>

      <!-- Time block -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('ocs.timeBlock') }}</label>
        <select class="ocs-control" v-model="sel.block" @change="onBlockChange"
          :disabled="!timeBlocks.length || loading.dayAvailability">
          <option value="">
            {{ loading.dayAvailability ? $t('common.loading') : $t('ocs.chooseTimeBlock') }}
          </option>
          <option
            v-for="blk in timeBlocks.filter(b => blockAvail[b.key]?.count > 0)"
            :key="blk.key"
            :value="blk.key"
          >
            {{ blk.label }} ({{ blockAvail[blk.key].count }})
          </option>
        </select>
      </div>

      <!-- Search button -->
      <div class="ocs-field">
        <label class="ocs-label">&nbsp;</label>
        <button class="ocs-button" :style="ocsBtnStyle" @click="loadTimeline"
          :disabled="!sel.block || loading.timeline">
          <span v-if="loading.timeline" class="spinner-border spinner-border-sm me-1"></span>
          {{ $t('ocs.search') }}
        </button>
      </div>

    </div>

    <!-- Helper / error message -->
    <p v-if="helperMsg" class="ocs-helper" :class="{ 'ocs-helper-error': isError }">
      <i v-if="isError" class="bi bi-exclamation-triangle-fill me-1"></i>
      {{ helperMsg }}
    </p>

    <!-- ── Stage ──────────────────────────────────────────────────────────── -->
    <div v-if="stageVisible" class="ocs-stage">

      <!-- Player -->
      <div class="ocs-player-panel">
        <!-- Teleport moves the wrap to <body> when fullscreen so that iOS Safari's
             overflow:hidden+border-radius clipping bug on ancestors cannot fire. -->
        <Teleport to="body" :disabled="!isAnyFullscreen">
        <!-- Dual-buffer: A and B stack in the same frame.
             The "front" one is visible+active; the "back" one silently preloads.
             We fullscreen the CONTAINER (not the individual <video>) so that
             the CSS slot-swap remains visible inside fullscreen mode. -->
        <div ref="playerWrap" class="ocs-player-wrap" :class="{ 'ocs-player-fs': isAnyFullscreen }"
          tabindex="0" @dblclick="onDblClick" @keydown="onKeyDown">
          <!-- Panzoom layer — zoom/pan applies only to the video, not to overlay buttons -->
          <div ref="panzoomEl" class="ocs-panzoom"
            :style="{ touchAction: zoomScale > 1 ? 'none' : '' }">
            <HlsVideoPlayer
              ref="playerA"
              :src="srcA"
              :autoplay="false"
              :play-trigger="playTriggerA"
              :controls="activeSlot === 0"
              :class="activeSlot === 0 ? 'ocs-video-front' : 'ocs-video-back'"
              controlslist="nofullscreen noremoteplayback nodownload"
              @ended="onSegmentEnded"
              @error="onPlayerError"
            />
            <HlsVideoPlayer
              ref="playerB"
              :src="srcB"
              :autoplay="false"
              :play-trigger="playTriggerB"
              :controls="activeSlot === 1"
              :class="activeSlot === 1 ? 'ocs-video-front' : 'ocs-video-back'"
              controlslist="nofullscreen noremoteplayback nodownload"
              @ended="onSegmentEnded"
              @error="onPlayerError"
            />
          </div>

          <!-- Overlay controls — always on top, never zoomed -->
          <button class="ocs-fs-btn"
            :aria-label="isAnyFullscreen ? 'Salir de pantalla completa' : 'Pantalla completa'"
            :title="isAnyFullscreen ? 'Salir de pantalla completa' : 'Pantalla completa'"
            @click="toggleFullscreen">
            <i :class="isAnyFullscreen ? 'bi bi-fullscreen-exit' : 'bi bi-fullscreen'"></i>
          </button>

          <!-- Zoom button column — right edge, vertically centred -->
          <div class="ocs-zoom-col" role="group" aria-label="Controles de zoom">
            <button class="ocs-zoom-btn" aria-label="Acercar" title="Acercar"
              @click="stepZoomIn" :disabled="zoomScale >= 4">+</button>
            <button class="ocs-zoom-btn" aria-label="Alejar" title="Alejar"
              @click="stepZoomOut" :disabled="zoomScale <= 1">−</button>
            <button class="ocs-zoom-btn ocs-zoom-btn-1x" :class="{ active: zoomScale > 1.01 }"
              aria-label="Restablecer zoom" title="Restablecer zoom"
              @click="resetZoom">1×</button>
          </div>

          <!-- Minimap: visible only when zoomed -->
          <div v-if="zoomScale > 1.01" class="ocs-minimap" aria-hidden="true">
            <div class="ocs-minimap-rect" :style="{
              left:   minimapRect.left   + '%',
              top:    minimapRect.top    + '%',
              width:  minimapRect.width  + '%',
              height: minimapRect.height + '%',
            }"></div>
          </div>

          <!-- Zoom level indicator (shown 1.5 s on change) -->
          <div v-if="zoomIndicatorLabel" class="ocs-zoom-indicator" aria-live="polite">
            {{ zoomIndicatorLabel }}
          </div>
        </div>
        </Teleport>
        <!-- Holds aspect-ratio space in the panel while the wrap is teleported to body -->
        <div v-if="isAnyFullscreen" class="ocs-player-placeholder"></div>

        <div class="ocs-now">
          <span>{{ currentLabel || $t('ocs.noSegmentSelected') }}</span>
          <div class="d-flex align-items-center gap-2">
            <span v-if="totalQueueDuration > 0" class="ocs-queue-timer">
              {{ fmtDuration(cumulativeTime) }} / {{ fmtDuration(totalQueueDuration) }}
            </span>
            <!-- Hold to record -->
            <button
              v-if="activeIdx >= 0"
              class="ocs-rec-inline-btn"
              :class="{ 'ocs-rec-inline-active': isRecording }"
              :title="isRecording ? $t('clip.stopRecord') : $t('clip.holdToRecord')"
              @pointerdown="onRecordStart"
              @pointerup="onRecordEnd"
              @pointercancel="onRecordEnd"
              @contextmenu.prevent
            >
              <span class="ocs-rec-inline-dot"></span>
              <span class="ocs-rec-inline-label">
                {{ isRecording ? $t('clip.recording') : $t('clip.holdToRecord') }}
              </span>
            </button>
          </div>
        </div>

<div v-if="segments.length" class="ocs-timeline-wrap">
          <div class="ocs-timeline">
            <div
              v-for="(seg, i) in segments" :key="i"
              class="ocs-seg-bar"
              :class="{ 'ocs-seg-active': activeIdx === i }"
              :style="segStyle(seg)"
              :title="`${fmtTime(seg.start)} – ${fmtTime(seg.end)}`"
              @click="playSegment(seg, 0, i)"
            ></div>
          </div>
          <p class="ocs-gap-note">{{ $t('ocs.gapNote') }}</p>
          <p v-if="statusMsg" class="ocs-status">{{ statusMsg }}</p>
        </div>

        <!-- ── Comments ──────────────────────────────────────────────── -->
        <div v-if="currentSegId" class="ocs-comments">
          <div class="ocs-comments-title">
            <i class="bi bi-chat-dots me-2" style="color:var(--gold);"></i>
            {{ $t('comment.title') }} ({{ segComments.length }})
          </div>

          <!-- Post form -->
          <div v-if="auth.isLoggedIn" class="ocs-comment-form">
            <div class="ocs-comment-input-wrap">
              <input type="text" class="ocs-control ocs-comment-input"
                v-model="newComment"
                :placeholder="$t('comment.placeholder')"
                @keyup.enter="postSegmentComment"
                maxlength="500" />
              <button class="ocs-picker-btn" @click.stop="toggleEmoji" type="button" title="Emoji">😊</button>
              <button class="ocs-picker-btn ocs-gif-btn" @click.stop="toggleGif" type="button" title="GIF">GIF</button>
              <!-- Emoji picker -->
              <div v-if="showEmoji" class="ocs-picker-popup" v-click-outside="closeEmoji">
                <EmojiPicker @select="insertEmoji" />
              </div>
              <!-- GIF picker -->
              <div v-if="showGif" class="ocs-picker-popup ocs-gif-popup" v-click-outside="closeGif">
                <GifPicker @select="sendGif" />
              </div>
            </div>
            <button class="ocs-button ocs-comment-btn" :style="ocsBtnStyle"
              @click="postSegmentComment"
              :disabled="!newComment.trim() || postingComment">
              <span v-if="postingComment" class="spinner-border spinner-border-sm"></span>
              <i v-else class="bi bi-send-fill"></i>
            </button>
          </div>
          <div v-else class="ocs-comment-login">
            <RouterLink to="/login" style="color:var(--gold);">{{ $t('comment.loginToComment') }}</RouterLink>
          </div>
          <div v-if="commentError" class="ocs-helper-error small mt-1">{{ commentError }}</div>

          <!-- List -->
          <div v-if="loadingComments" class="ocs-empty">
            <span class="spinner-border spinner-border-sm me-1" style="color:var(--gold);"></span>
          </div>
          <div v-else-if="segComments.length === 0" class="ocs-empty">{{ $t('comment.noComments') }}</div>
          <div v-else class="ocs-comment-list">
            <div v-for="c in segComments" :key="c.id" class="ocs-comment-row">
              <div class="ocs-comment-avatar">
                <img v-if="auth.isLoggedIn && c.userProfilePictureUrl"
                  :src="getMediaUrl(c.userProfilePictureUrl)"
                  class="w-100 h-100 rounded-circle" style="object-fit:cover;" />
                <span v-else>{{ c.userFullName?.[0] || '?' }}</span>
              </div>
              <div class="flex-grow-1">
                <div class="ocs-comment-meta">
                  <span class="ocs-comment-name">{{ c.userFullName }}</span>
                  <span class="ocs-comment-time">{{ fromNow(c.createdAt) }}</span>
                  <button v-if="auth.user?.id === c.userId"
                    class="btn btn-sm btn-link p-0 ms-auto" style="color:#f87171;"
                    @click="deleteSegmentComment(c.id)">
                    <i class="bi bi-trash3 small"></i>
                  </button>
                </div>
                <img v-if="c.isGif" :src="c.content" class="ocs-comment-gif" :alt="$t('comment.gif')" />
                <p v-else class="ocs-comment-body">{{ c.content }}</p>
              </div>
            </div>
          </div>
        </div>

      </div>

      <!-- Segments sidebar -->
      <div class="ocs-side-panel">
        <div class="ocs-side-title">{{ $t('ocs.segments') }}</div>

        <div v-if="loading.timeline" class="ocs-empty">
          <span class="spinner-border spinner-border-sm me-1"></span>{{ $t('common.loading') }}
        </div>
        <div v-else-if="!segments.length" class="ocs-empty">{{ $t('ocs.noSegmentsForBlock') }}</div>
        <div
          v-else
          v-for="(seg, i) in segments" :key="i"
          class="ocs-row"
          :class="{ 'ocs-row-active': activeIdx === i }"
          @click="playSegment(seg, 0, i)"
        >
          <img :src="seg.thumb || ''" :alt="`Seg ${i + 1}`" class="ocs-thumb"
            @error="($event.target.style.display='none')" />
          <div>
            <div class="ocs-row-title">{{ selectedZoneName }}</div>
            <div class="ocs-row-meta">
              {{ fmtTime(seg.start) }} – {{ fmtTime(seg.end) }}<br />
              {{ seg.duration }}s
            </div>
          </div>
        </div>
      </div>

    </div>

    <!-- Empty state -->
    <div v-else-if="!loading.businesses" class="text-center py-5 text-muted">
      <i class="bi bi-camera-video display-4"></i>
      <p class="mt-3">{{ $t('ocs.selectToStart') }}</p>
    </div>

  </div>

  <!-- ── Share clip modal ──────────────────────────────────────────────────── -->
  <Teleport to="body">
    <div v-if="showShareModal" class="ocs-share-overlay" @click.self="closeShareModal">
      <div class="ocs-share-sheet">
        <button class="ocs-share-close" @click="closeShareModal">
          <i class="bi bi-x-lg"></i>
        </button>
        <div class="ocs-share-icon">🎬</div>
        <h3 class="ocs-share-title">{{ $t('clip.sharePlay') }}</h3>

        <button class="ocs-share-btn ocs-share-wa" @click="shareViaWhatsApp">
          {{ $t('clip.downloadWhatsApp') }} <i class="bi bi-whatsapp"></i>
        </button>
        <button class="ocs-share-btn" @click="copyClipLink">
          {{ clipLinkCopied ? $t('clip.linkCopied') : $t('clip.copyLink') }}
          <i :class="clipLinkCopied ? 'bi bi-check-lg' : 'bi bi-clipboard'"></i>
        </button>
      </div>
    </div>
  </Teleport>

</template>

<script setup>
import { ref, reactive, computed, onMounted, onBeforeUnmount, nextTick, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { businessApi } from '@/api/businesses'
import { locationApi } from '@/api/locations'
import { zoneApi }     from '@/api/zones'
import { ocsApi }      from '@/api/ocs'
import { commentApi }  from '@/api/comments'
import { useAuthStore } from '@/stores/auth'
import { useProductStore } from '@/stores/product'
import { fromNow }     from '@/utils/dateUtils'
import { getMediaUrl } from '@/utils/media'
import HlsVideoPlayer  from '@/components/video/HlsVideoPlayer.vue'
import EmojiPicker from '@/components/comments/EmojiPicker.vue'
import GifPicker   from '@/components/comments/GifPicker.vue'

const { t } = useI18n()
const route  = useRoute()
const auth   = useAuthStore()

const ACCENTS = {
  sports:      { color: '#00e676', text: '#000' },
  empresas:    { color: '#3b82f6', text: '#fff' },
  experiences: { color: '#f5a623', text: '#000' },
  default:     { color: '#f0a500', text: '#000' },
}
const productStore = useProductStore()
const accent = computed(() => ACCENTS[productStore.active] ?? ACCENTS.default)
const ocsBtnStyle = computed(() => ({ background: accent.value.color, color: accent.value.text }))

// ── Dual-buffer player (Netflix-style seamless advance) ──────────────────────
// Two HlsVideoPlayer instances stacked in the same frame.
// While slot A is playing, slot B silently preloads the next segment.
// On @ended we swap which slot is "front" and immediately play — no loader visible.
const playerA       = ref(null)
const playerB       = ref(null)
const playerWrap    = ref(null)     // container div — we fullscreen THIS, not the <video>
const panzoomEl     = ref(null)     // inner zoom/pan layer
const zoomScale     = ref(1)
const minimapRect        = reactive({ left: 0, top: 0, width: 100, height: 100 })
const zoomIndicatorLabel = ref('')
let _zoomIndTimer = null
let _lastTapTime  = 0
let _lastTapX     = 0
let _lastTapY     = 0

// ── Pinch-to-zoom · scroll-wheel zoom · mouse-drag pan · touch-drag pan ──────
// Rules:
//   2-finger touch          → pinch zoom (always)
//   scroll wheel            → zoom
//   left-click drag         → pan (desktop, only when scale > 1)
//   1-finger drag           → pan (mobile, only when scale > 1);
//                             taps pass through to native video controls

let _scale      = 1
let _panX       = 0   // element-space translate (before scale)
let _panY       = 0
let _pinchDist  = 0
let _pinchBase  = 1
// Mouse drag
let _dragging   = false
let _dragLastX  = 0
let _dragLastY  = 0
// Touch pan (single finger while zoomed)
const _TP_THRESHOLD = 6   // px movement before pan locks in
let _tpActive   = false
let _tpMoved    = false
let _tpStartX   = 0
let _tpStartY   = 0
let _tpBasePanX = 0
let _tpBasePanY = 0

function _dist(touches) {
  const dx = touches[0].clientX - touches[1].clientX
  const dy = touches[0].clientY - touches[1].clientY
  return Math.sqrt(dx * dx + dy * dy)
}

// Keeps pan within bounds so no black edges appear at any zoom level.
function _clampPan() {
  const el = panzoomEl.value
  if (!el || _scale <= 1) { _panX = 0; _panY = 0; return }
  const maxX = (el.offsetWidth  / 2) * (1 - 1 / _scale)
  const maxY = (el.offsetHeight / 2) * (1 - 1 / _scale)
  _panX = Math.max(-maxX, Math.min(maxX, _panX))
  _panY = Math.max(-maxY, Math.min(maxY, _panY))
}

function _applyTransform() {
  const el = panzoomEl.value
  if (!el) return
  zoomScale.value = _scale
  if (_scale <= 1) {
    el.style.transform = ''
    el.style.cursor    = ''
    minimapRect.left = 0; minimapRect.top = 0
    minimapRect.width = 100; minimapRect.height = 100
  } else {
    el.style.transform = `scale(${_scale}) translate(${_panX}px, ${_panY}px)`
    el.style.cursor    = _dragging ? 'grabbing' : 'grab'
    const pct = 100 / _scale
    const cx  = 50 - (_panX / el.offsetWidth)  * 100
    const cy  = 50 - (_panY / el.offsetHeight) * 100
    minimapRect.width  = pct
    minimapRect.height = pct
    minimapRect.left   = Math.max(0, Math.min(100 - pct, cx - pct / 2))
    minimapRect.top    = Math.max(0, Math.min(100 - pct, cy - pct / 2))
  }
}

function _applyScale(s) {
  _scale = Math.max(1, Math.min(4, s))
  if (_scale === 1) { _panX = 0; _panY = 0 } else _clampPan()
  _applyTransform()
  _showZoomIndicator()
}

// ── Touch handlers ────────────────────────────────────────────────────────────
function onTouchStart(e) {
  if (e.touches.length === 2) {
    // Two fingers: pinch zoom — cancel any touch pan in progress
    _tpActive = false
    e.preventDefault()
    _pinchDist = _dist(e.touches)
    _pinchBase = _scale
  } else if (e.touches.length === 1 && _scale > 1) {
    // Single finger while zoomed: start potential pan
    _tpActive   = true
    _tpMoved    = false
    _tpStartX   = e.touches[0].clientX
    _tpStartY   = e.touches[0].clientY
    _tpBasePanX = _panX
    _tpBasePanY = _panY
    // Don't preventDefault yet — taps still reach native video controls
  }
}

function onTouchMove(e) {
  if (e.touches.length === 2) {
    e.preventDefault()
    _applyScale(_pinchBase * (_dist(e.touches) / _pinchDist))
    return
  }
  if (e.touches.length === 1 && _tpActive) {
    const dx = e.touches[0].clientX - _tpStartX
    const dy = e.touches[0].clientY - _tpStartY
    // Only lock into pan mode once the finger has moved past the threshold
    if (!_tpMoved && Math.sqrt(dx * dx + dy * dy) < _TP_THRESHOLD) return
    e.preventDefault()   // now block scroll / native seek
    _tpMoved = true
    _panX = _tpBasePanX + dx / _scale
    _panY = _tpBasePanY + dy / _scale
    _clampPan()
    _applyTransform()
  }
}

function onTouchEnd(e) {
  const wasMoving = _tpMoved
  _tpActive = false
  _tpMoved  = false
  // Double-tap: a tap (1 touch, no pan movement) within 300 ms of the previous tap
  if (e.changedTouches.length === 1 && !wasMoving) {
    const now = Date.now()
    const t   = e.changedTouches[0]
    if (now - _lastTapTime < 300 &&
        Math.abs(t.clientX - _lastTapX) < 30 &&
        Math.abs(t.clientY - _lastTapY) < 30) {
      _lastTapTime = 0
      const wrap = playerWrap.value
      if (!wrap) return
      const rect = wrap.getBoundingClientRect()
      if (t.clientY - rect.top > rect.height * 0.85) return  // skip native controls zone
      if (_scale > 1.01) {
        resetZoom()
      } else {
        const el = panzoomEl.value
        if (!el) return
        _panX = -(t.clientX - rect.left - el.offsetWidth  / 2)
        _panY = -(t.clientY - rect.top  - el.offsetHeight / 2)
        _applyScale(2)
      }
    } else {
      _lastTapTime = now
      _lastTapX    = t.clientX
      _lastTapY    = t.clientY
    }
  }
}

// ── Mouse handlers (desktop) ──────────────────────────────────────────────────
function onPanStart(e) {
  if (_scale <= 1 || e.button !== 0) return
  _dragging  = true
  _dragLastX = e.clientX
  _dragLastY = e.clientY
  _applyTransform()
}

function onPanMove(e) {
  if (!_dragging) return
  _panX += (e.clientX - _dragLastX) / _scale
  _panY += (e.clientY - _dragLastY) / _scale
  _dragLastX = e.clientX
  _dragLastY = e.clientY
  _clampPan()
  _applyTransform()
}

function onPanEnd() {
  if (!_dragging) return
  _dragging = false
  _applyTransform()
}

function onWheelZoom(e) {
  e.preventDefault()
  _applyScale(_scale * (e.deltaY < 0 ? 1.1 : 0.9))
}

function resetZoom() {
  _scale = 1; _panX = 0; _panY = 0
  _applyTransform()
  clearTimeout(_zoomIndTimer)
  zoomIndicatorLabel.value = ''
}

function _showZoomIndicator() {
  if (_scale <= 1) return
  const s = _scale
  zoomIndicatorLabel.value = `${Number.isInteger(s) ? s : s.toFixed(1)}×`
  clearTimeout(_zoomIndTimer)
  _zoomIndTimer = setTimeout(() => { zoomIndicatorLabel.value = '' }, 1500)
}

function stepZoomIn()  { _applyScale(_scale + 0.5) }
function stepZoomOut() { _applyScale(_scale - 0.5) }

function onDblClick(e) {
  const wrap = playerWrap.value
  if (!wrap) return
  const rect = wrap.getBoundingClientRect()
  if (e.clientY - rect.top > rect.height * 0.85) return  // skip native controls zone
  if (_scale > 1.01) {
    resetZoom()
  } else {
    const el = panzoomEl.value
    if (!el) return
    _panX = -(e.clientX - rect.left - el.offsetWidth  / 2)
    _panY = -(e.clientY - rect.top  - el.offsetHeight / 2)
    _applyScale(2)
  }
}

function onKeyDown(e) {
  const handled = ['+', '=', '-', '0', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown']
  if (!handled.includes(e.key)) return
  e.preventDefault()
  const panStep = (panzoomEl.value?.offsetWidth ?? 300) / 10
  switch (e.key) {
    case '+': case '=': stepZoomIn();  break
    case '-':           stepZoomOut(); break
    case '0':           resetZoom();   break
    case 'ArrowLeft':   if (_scale > 1) { _panX += panStep; _clampPan(); _applyTransform() } break
    case 'ArrowRight':  if (_scale > 1) { _panX -= panStep; _clampPan(); _applyTransform() } break
    case 'ArrowUp':     if (_scale > 1) { _panY += panStep; _clampPan(); _applyTransform() } break
    case 'ArrowDown':   if (_scale > 1) { _panY -= panStep; _clampPan(); _applyTransform() } break
  }
}

function _registerZoom() {
  const w = playerWrap.value
  if (!w) return
  w.addEventListener('touchstart', onTouchStart, { passive: false })
  w.addEventListener('touchmove',  onTouchMove,  { passive: false })
  w.addEventListener('touchend',   onTouchEnd)
  w.addEventListener('wheel',      onWheelZoom,  { passive: false })
  w.addEventListener('mousedown',  onPanStart)
  w.addEventListener('mousemove',  onPanMove)
  w.addEventListener('mouseup',    onPanEnd)
  w.addEventListener('mouseleave', onPanEnd)
}

function _unregisterZoom() {
  const w = playerWrap.value
  if (!w) return
  w.removeEventListener('touchstart', onTouchStart)
  w.removeEventListener('touchmove',  onTouchMove)
  w.removeEventListener('touchend',   onTouchEnd)
  w.removeEventListener('wheel',      onWheelZoom)
  w.removeEventListener('mousedown',  onPanStart)
  w.removeEventListener('mousemove',  onPanMove)
  w.removeEventListener('mouseup',    onPanEnd)
  w.removeEventListener('mouseleave', onPanEnd)
}

const srcA          = ref(null)
const srcB          = ref(null)
const activeSlot    = ref(0)        // 0 = A is front/playing, 1 = B is front/playing
const playTriggerA  = ref(0)        // increment → HlsVideoPlayer plays A (post-flush)
const playTriggerB  = ref(0)        // increment → HlsVideoPlayer plays B (post-flush)
const isFullscreen  = ref(false)

// ── Queue-level time tracking ─────────────────────────────────────────────────
const currentSegmentTime = ref(0)   // live currentTime of the active segment (seconds)

const totalQueueDuration = computed(() =>
  segments.value.reduce((s, seg) => s + (seg.duration ?? 0), 0)
)

const completedDuration = computed(() => {
  if (activeIdx.value <= 0) return 0
  return segments.value
    .slice(0, activeIdx.value)
    .reduce((s, seg) => s + (seg.duration ?? 0), 0)
})

const cumulativeTime = computed(() => completedDuration.value + currentSegmentTime.value)

/** Format seconds → M:SS or H:MM:SS */
function fmtDuration(totalSec) {
  const s = Math.floor(totalSec)
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  const sec = s % 60
  if (h > 0) return `${h}:${String(m).padStart(2, '0')}:${String(sec).padStart(2, '0')}`
  return `${m}:${String(sec).padStart(2, '0')}`
}

let stopTimeTracker = null
function startTimeTracker(activeComp) {
  stopTimeTracker?.()
  currentSegmentTime.value = 0
  const v = vid(activeComp)
  if (!v) return
  const onTimeUpdate = () => { currentSegmentTime.value = v.currentTime || 0 }
  v.addEventListener('timeupdate', onTimeUpdate)
  stopTimeTracker = () => v.removeEventListener('timeupdate', onTimeUpdate)
}

// ── Fullscreen — YouTube model ───────────────────────────────────────────────
// Two independent modes, matching YouTube's mobile behaviour:
//
//  1. AUTO-LANDSCAPE (JS matchMedia + Teleport):
//     Rotate phone to landscape → player teleports to <body> and fills screen.
//     Rotate back to portrait   → player returns to normal layout automatically.
//     Using Teleport instead of CSS-only because iOS Safari WebKit clips
//     position:fixed children inside any ancestor with overflow:hidden+border-radius.
//
//  2. MANUAL FULLSCREEN (cssFs ref + Teleport):
//     User taps the fullscreen button → player fills screen in ANY orientation.
//     Persists through rotation until the user taps X.
//     Needed because iOS Safari doesn't support requestFullscreen() on divs.
//
// isAnyFullscreen drives the Teleport and the player-fs CSS class.
// cssFs tracks MANUAL state so toggling the button works correctly.
const cssFs       = ref(false)
const isLandscape = ref(false)
const isAnyFullscreen = computed(() => cssFs.value || isLandscape.value)

function toggleFullscreen() {
  cssFs.value = !cssFs.value
  isFullscreen.value = cssFs.value
}

let _landscapeMQ = null
function _onLandscapeChange(e) { isLandscape.value = e.matches }
function _setupLandscapeListener() {
  _landscapeMQ = window.matchMedia('screen and (orientation: landscape) and (max-height: 480px)')
  _landscapeMQ.addEventListener('change', _onLandscapeChange)
  isLandscape.value = _landscapeMQ.matches
}
function _teardownLandscapeListener() {
  _landscapeMQ?.removeEventListener('change', _onLandscapeChange)
  _landscapeMQ = null
}


const dateInputRef = ref(null)

/** Earliest selectable date — 14 days ago (matches the DB cleanup job) */
const minDate = computed(() => {
  const d = new Date()
  d.setDate(d.getDate() - 14)
  return d.toISOString().slice(0, 10)   // "YYYY-MM-DD"
})

function openDatePicker() {
  if (dateInputRef.value && !dateInputRef.value.disabled) {
    dateInputRef.value.showPicker?.()
  }
}

// ── Clip recording (hold-to-record) ──────────────────────────────────────────
const isRecording    = ref(false)
const showShareModal = ref(false)
const clipLinkCopied = ref(false)
let mediaRecorder    = null
let recordedChunks   = []
let recordedBlob     = null
let recordedMime     = ''
let rafId            = null   // requestAnimationFrame handle for canvas draw loop

// Preferred MIME types — MP4/H.264 first so clips play everywhere natively
const preferredMimeTypes = [
  'video/mp4;codecs=avc1,mp4a.40.2',
  'video/mp4;codecs=avc1',
  'video/mp4',
  'video/webm;codecs=h264,opus',
  'video/webm;codecs=vp9,opus',
  'video/webm;codecs=vp8,opus',
  'video/webm',
]

function onRecordStart(e) {
  try { e.currentTarget?.setPointerCapture(e.pointerId) } catch (_) {}

  if (isRecording.value || typeof MediaRecorder === 'undefined') return

  const activeComp = activeSlot.value === 0 ? playerA.value : playerB.value
  const v = vid(activeComp)
  if (!v) return

  recordedChunks = []
  const mimeType = preferredMimeTypes.find(t => MediaRecorder.isTypeSupported(t)) ?? ''

  const startRecorder = (stream) => {
    try {
      const opts = mimeType ? { mimeType } : {}
      mediaRecorder = new MediaRecorder(stream, opts)
      recordedMime  = mediaRecorder.mimeType || mimeType || 'video/webm'

      mediaRecorder.ondataavailable = ev => { if (ev.data?.size > 0) recordedChunks.push(ev.data) }
      mediaRecorder.onstop = () => {
        if (!recordedChunks.length) return
        recordedBlob = new Blob(recordedChunks, { type: recordedMime })
        recordedChunks = []
        showShareModal.value = true
      }

      mediaRecorder.start(100)
      isRecording.value = true
    } catch (err) {
      console.error('MediaRecorder start failed:', err)
    }
  }

  // Strategy 1: captureStream() on the <video> element — preserves audio (Chrome/Firefox/Android)
  if (typeof v.captureStream === 'function') {
    try { startRecorder(v.captureStream()); return } catch (_) { /* fall through */ }
  }

  // Strategy 2: canvas draw-loop — video-only fallback (Safari / iOS)
  if (typeof document.createElement('canvas').captureStream !== 'function') return

  const canvas = document.createElement('canvas')
  canvas.width  = v.videoWidth  || 1280
  canvas.height = v.videoHeight || 720
  const ctx = canvas.getContext('2d')

  startRecorder(canvas.captureStream(30))

  if (isRecording.value) {
    const drawLoop = () => {
      if (!isRecording.value) return
      ctx.drawImage(v, 0, 0, canvas.width, canvas.height)
      rafId = requestAnimationFrame(drawLoop)
    }
    drawLoop()
  }
}

function onRecordEnd() {
  if (!isRecording.value) return
  isRecording.value = false
  if (rafId) { cancelAnimationFrame(rafId); rafId = null }
  if (mediaRecorder && mediaRecorder.state !== 'inactive') {
    mediaRecorder.stop()   // triggers onstop → opens share modal
  }
}

function closeShareModal() {
  showShareModal.value = false
  clipLinkCopied.value = false
  recordedBlob   = null
  recordedChunks = []
}

/** Build a shareable app deep-link encoding the current selection. */
function buildShareLink() {
  const url = new URL(window.location.href)
  url.search = ''
  url.searchParams.set('businessId', sel.businessId)
  url.searchParams.set('locationId', sel.locationId)
  url.searchParams.set('zoneId', sel.zoneId)
  url.searchParams.set('date', sel.dateFrom)
  url.searchParams.set('blk', sel.block)
  if (activeIdx.value >= 0) url.searchParams.set('seg', String(activeIdx.value))
  return url.toString()
}

async function shareViaWhatsApp() {
  if (recordedBlob) {
    const ext  = recordedMime.includes('mp4') ? 'mp4' : 'webm'
    const label = currentLabel.value.replace(/[: –]+/g, '-')
    const file  = new File([recordedBlob], `clip-${label}.${ext}`, { type: recordedBlob.type })
    if (navigator.canShare?.({ files: [file] })) {
      try { await navigator.share({ files: [file], title: t('clip.sharePlay') }); return }
      catch (e) { if (e.name === 'AbortError') return }
    }
  }
  // Fallback — share app deep-link via WhatsApp
  const url  = buildShareLink()
  const text = `${t('clip.sharePlay')}: ${currentLabel.value}`
  if (navigator.share) {
    try { await navigator.share({ url, title: t('clip.sharePlay'), text }); return }
    catch (e) { if (e.name === 'AbortError') return }
  }
  window.open(`https://wa.me/?text=${encodeURIComponent(text + '\n' + url)}`, '_blank')
}

async function copyClipLink() {
  const text = buildShareLink()
  try {
    await navigator.clipboard.writeText(text)
    clipLinkCopied.value = true
    setTimeout(() => { clipLinkCopied.value = false }, 2500)
  } catch { /* ignore */ }
}

const businesses = ref([])
const locations  = ref([])
const zones      = ref([])
const daySegs    = ref([])
const segments   = ref([])
const timeBlocks = ref([])
const blockAvail = ref({})
const activeIdx   = ref(-1)
const currentLabel = ref('')
const offsetLabel  = ref('')
const statusMsg    = ref('')

// ── Reactive helper message (re-evaluates on locale change) ───────────────────
const helperData = reactive({ key: '', params: {}, error: false })
const helperMsg  = computed(() => helperData.key ? t(helperData.key, helperData.params) : '')
const isError    = computed(() => helperData.error)

// ── Comments ──────────────────────────────────────────────────────────────────
const segComments      = ref([])
const loadingComments  = ref(false)
const newComment       = ref('')
const postingComment   = ref(false)
const commentError     = ref('')
const currentSegId     = ref(null)
const showEmoji        = ref(false)
const showGif          = ref(false)

// ── Click-outside directive (closes pickers when clicking elsewhere) ──────────
const vClickOutside = {
  mounted(el, binding) {
    el._clickOutside = (e) => { if (!el.contains(e.target)) binding.value(e) }
    document.addEventListener('click', el._clickOutside)
  },
  unmounted(el) { document.removeEventListener('click', el._clickOutside) }
}

function toggleEmoji() { showEmoji.value = !showEmoji.value; showGif.value = false }
function toggleGif()   { showGif.value   = !showGif.value;  showEmoji.value = false }
function closeEmoji()  { showEmoji.value = false }
function closeGif()    { showGif.value   = false }
function insertEmoji(emoji) { newComment.value += emoji }

async function sendGif(url) {
  showGif.value    = false
  postingComment.value = true
  commentError.value   = ''
  try {
    const { data } = await commentApi.create({ videoId: currentSegId.value, content: url, isGif: true })
    segComments.value.unshift(data)
  } catch (e) {
    commentError.value = e.response?.data?.error || t('comment.failedToPost')
  } finally {
    postingComment.value = false
  }
}

const loading = reactive({
  businesses: false, locations: false, zones: false,
  dayAvailability: false, timeline: false,
})

const sel = reactive({
  businessId: '', locationId: '', zoneId: '',
  dateFrom: '', dateTo: '', block: '',
})

// ── Computed ──────────────────────────────────────────────────────────────────
const cameraZones = computed(() => zones.value.filter(z => z.cameraSlug))

const selectedZoneName = computed(() =>
  zones.value.find(z => z.id === sel.zoneId)?.name ?? ''
)

const stageVisible = computed(() => segments.value.length > 0 || loading.timeline)
watch(stageVisible, async val => {
  await nextTick()
  if (val) _registerZoom(); else _unregisterZoom()
})

// ── Helpers ───────────────────────────────────────────────────────────────────
function fmtTime(iso) {
  // Display in Costa Rica local time (UTC-6, no DST)
  return new Date(new Date(iso).getTime() + CR_OFFSET_MS)
    .toISOString().slice(11, 19)
}

function fmtDate(iso) {
  return new Date(iso).toISOString().slice(0, 10)
}

// ── Costa Rica time helpers (UTC-6, no DST) ───────────────────────────────────
const CR_OFFSET_MS = -6 * 60 * 60 * 1000   // UTC-6  →  UTC = CR + 6 h

/** "HH:MM" in CR local time for a given UTC Date */
function crHHMM(utcDate) {
  return new Date(utcDate.getTime() + CR_OFFSET_MS)
    .toISOString().slice(11, 16)
}

/** "YYYY-MM-DD" in CR local time for a given UTC Date */
function crDateStr(utcDate) {
  return new Date(utcDate.getTime() + CR_OFFSET_MS)
    .toISOString().slice(0, 10)
}

/**
 * Convert a CR calendar date string ("YYYY-MM-DD") to the UTC Date that
 * represents the START of that CR day (CR 00:00 = UTC 06:00 same day).
 */
function crDayStartUtc(dateStr) {
  return new Date(new Date(`${dateStr}T00:00:00Z`).getTime() - CR_OFFSET_MS)
}

/**
 * Convert a CR calendar date string ("YYYY-MM-DD") to the UTC Date that
 * represents the END of that CR day (CR 23:59:59 = UTC 05:59:59 next day).
 */
function crDayEndUtc(dateStr) {
  return new Date(new Date(`${dateStr}T23:59:59Z`).getTime() - CR_OFFSET_MS)
}

/** Build 30-min blocks for the full date range dateFrom..dateTo (CR dates).
 *  cursor/end are expressed in UTC so that block keys and ISO values align
 *  with what the API returns, but labels are shown in CR local time. */
function buildBlocks(dateFrom, dateTo) {
  const out = []
  const multiDay = dateFrom !== dateTo
  const cursor = crDayStartUtc(dateFrom)   // CR 00:00 → UTC 06:00
  const end    = crDayEndUtc(dateTo)       // CR 23:59:59 → UTC next-day 05:59:59

  while (cursor <= end) {
    const blockEnd = new Date(cursor)
    blockEnd.setUTCMinutes(blockEnd.getUTCMinutes() + 30)

    // Keys / ISO values remain UTC for API calls
    const key = cursor.toISOString().replace('.000Z', 'Z')

    // Labels are shown in Costa Rica local time (UTC-6)
    const startStr = crHHMM(cursor)
    const endStr   = crHHMM(blockEnd)
    const dateStr  = crDateStr(cursor)
    const label    = multiDay ? `${dateStr} ${startStr}` : `${startStr} – ${endStr}`

    out.push({ key, label, startIso: key, endIso: blockEnd.toISOString().replace('.000Z', 'Z') })
    cursor.setUTCMinutes(cursor.getUTCMinutes() + 30)
  }
  return out
}

function calcAvailability(blocks, segs) {
  const avail = {}
  for (const blk of blocks) {
    const blkStart = new Date(blk.startIso).getTime()
    const blkEnd   = new Date(blk.endIso).getTime()
    const overlapping = segs.filter(s => {
      const s0 = new Date(s.start).getTime()
      const s1 = new Date(s.end).getTime()
      return s0 < blkEnd && s1 > blkStart
    })
    const seconds = overlapping.reduce((sum, s) => {
      const s0 = Math.max(new Date(s.start).getTime(), blkStart)
      const s1 = Math.min(new Date(s.end).getTime(), blkEnd)
      return sum + Math.max(0, (s1 - s0) / 1000)
    }, 0)
    avail[blk.key] = { count: overlapping.length, seconds }
  }
  return avail
}

function segStyle(seg) {
  const blk = timeBlocks.value.find(b => b.key === sel.block)
  if (!blk) return {}
  const rangeStart = new Date(blk.startIso).getTime()
  const rangeEnd   = new Date(blk.endIso).getTime()
  const total = Math.max(1, rangeEnd - rangeStart)
  const s0 = new Date(seg.start).getTime()
  const s1 = new Date(seg.end).getTime()
  return {
    left:  `${Math.max(0, ((s0 - rangeStart) / total) * 100)}%`,
    width: `${Math.max(0.25, ((s1 - s0) / total) * 100)}%`,
  }
}

function setHelper(key, params = {}, error = false) {
  // Guard: if params is passed as a boolean (legacy calls), treat it as the error flag
  if (typeof params === 'boolean') { error = params; params = {} }
  helperData.key    = key
  helperData.params = params
  helperData.error  = error
}

/** Deterministic UUID from zoneId + segment start — no backend changes needed */
function makeSegmentId(zoneId, start) {
  const raw = zoneId.replace(/-/g, '')
  let h = 5381
  for (const c of start) h = ((h * 33) ^ c.charCodeAt(0)) >>> 0
  const hx = h.toString(16).padStart(8, '0')
  const mixed = raw.slice(0, 20) + hx + raw.slice(28, 32)
  return [mixed.slice(0,8), mixed.slice(8,12),
    '4' + mixed.slice(13,16), '8' + mixed.slice(17,20),
    mixed.slice(20,32)].join('-')
}

async function loadSegmentComments(segId) {
  currentSegId.value = segId
  segComments.value  = []
  loadingComments.value = true
  try {
    const { data } = await commentApi.getByVideo(segId)
    segComments.value = Array.isArray(data) ? data : []
  } catch { segComments.value = [] }
  finally { loadingComments.value = false }
}

async function postSegmentComment() {
  if (!newComment.value.trim() || postingComment.value || !currentSegId.value) return
  postingComment.value = true
  commentError.value   = ''
  try {
    const { data } = await commentApi.create({ videoId: currentSegId.value, content: newComment.value.trim() })
    segComments.value.unshift(data)
    newComment.value = ''
  } catch (e) {
    commentError.value = e.response?.data?.error || t('comment.failedToPost')
  } finally {
    postingComment.value = false
  }
}

async function deleteSegmentComment(id) {
  try {
    await commentApi.delete(id)
    segComments.value = segComments.value.filter(c => c.id !== id)
  } catch { /* ignore */ }
}

function resetPlayer() {
  stopEndWatcher?.();  stopEndWatcher  = null
  stopTimeTracker?.(); stopTimeTracker = null
  currentSegmentTime.value = 0
  segments.value     = []
  activeIdx.value    = -1
  currentLabel.value = ''
  offsetLabel.value  = ''
  statusMsg.value    = ''
  srcA.value         = null
  srcB.value         = null
  activeSlot.value   = 0
  playTriggerA.value = 0
  playTriggerB.value = 0
  segComments.value  = []
  currentSegId.value = null
  newComment.value   = ''
  commentError.value = ''
  resetZoom()
}

function onPlayerError(msg) {
  statusMsg.value = msg || t('ocs.errorGeneric')
}

// ── Dual-buffer helpers ───────────────────────────────────────────────────────

/** Raw video element from a HlsVideoPlayer component ref */
// Vue 3 auto-unwraps refs exposed via defineExpose, so videoEl IS the HTMLVideoElement
function vid(playerComp) { return playerComp?.videoEl ?? null }

/** Silence a video without touching Vue props (instant, no batch delay) */
function silencePlayer(playerComp) {
  const v = vid(playerComp)
  if (v) { v.muted = true; v.volume = 0 }
}

/** Un-mute and play. Uses play-muted-then-unmute so Chrome autoplay policy
 *  never blocks us (muted autoplay is always allowed), then unmutes once the
 *  promise resolves. We never touch Vue props so Vue re-renders cannot reset
 *  the mute state we set here. */
function startPlayback(playerComp, offset = 0) {
  const v = vid(playerComp)
  if (!v) return

  if (offset > 0) v.currentTime = offset

  // Play muted first — always permitted by Chrome autoplay policy
  v.muted  = true
  v.volume = 0
  v.play()
    .then(() => {
      // Unmute only after playback is confirmed running
      v.muted  = false
      v.volume = 1
    })
    .catch(() => {
      // If even muted play failed, still unmute so we're ready for a retry
      v.muted  = false
      v.volume = 1
    })
}

// ── End-proximity watcher ─────────────────────────────────────────────────────
// While segment N plays we watch its timeupdate. When < 3 s remain we silently
// pre-start the back player so it is already running when @ended fires.
// On swap we just unmute it — truly zero-gap.
let stopEndWatcher = null

function startEndWatcher(activeComp, preloadComp) {
  stopEndWatcher?.()
  const v = vid(activeComp)
  if (!v) return

  let preStarted = false
  function check() {
    if (preStarted) return
    const rem = v.duration - v.currentTime
    if (Number.isFinite(rem) && rem > 0 && rem < 3) {
      preStarted = true
      const pv = vid(preloadComp)
      if (pv) { pv.muted = true; pv.volume = 0; pv.play().catch(() => {}) }
    }
  }

  v.addEventListener('timeupdate', check)
  stopEndWatcher = () => v.removeEventListener('timeupdate', check)
}

// ── Cascade handlers ──────────────────────────────────────────────────────────
async function onBusinessChange() {
  Object.assign(sel, { locationId: '', zoneId: '', dateFrom: '', dateTo: '', block: '' })
  locations.value = []; zones.value = []; timeBlocks.value = []; blockAvail.value = {}; daySegs.value = []
  resetPlayer()
  if (!sel.businessId) { setHelper('ocs.selectBusiness'); return }
  setHelper('ocs.selectLocation')
  loading.locations = true
  try { const { data } = await locationApi.getByBusiness(sel.businessId); locations.value = data }
  finally { loading.locations = false }
}

async function onLocationChange() {
  Object.assign(sel, { zoneId: '', dateFrom: '', dateTo: '', block: '' })
  zones.value = []; timeBlocks.value = []; blockAvail.value = {}; daySegs.value = []
  resetPlayer()
  if (!sel.locationId) { setHelper('ocs.selectLocation'); return }
  setHelper('ocs.selectCamera')
  loading.zones = true
  try {
    const { data } = await zoneApi.getByLocation(sel.locationId)
    zones.value = data
    if (!data.some(z => z.cameraSlug)) setHelper('ocs.noCameraZones')
  } finally { loading.zones = false }
}

function onZoneChange() {
  Object.assign(sel, { dateFrom: '', dateTo: '', block: '' })
  timeBlocks.value = []; blockAvail.value = {}; daySegs.value = []
  resetPlayer()
  if (sel.zoneId) {
    sel.dateFrom = crDateStr(new Date())   // default to today in CR time
    onDateChange()                         // auto-load time blocks for today
  } else {
    setHelper('ocs.selectCamera')
  }
}

async function onDateChange() {
  sel.block = ''
  timeBlocks.value = []; blockAvail.value = {}; daySegs.value = []
  resetPlayer()

  // Single date picker: always query just the selected day
  sel.dateTo = sel.dateFrom
  if (!sel.zoneId || !sel.dateFrom) return

  setHelper('ocs.loadingAvailability')
  loading.dayAvailability = true
  try {
    // Query the full UTC range that covers the selected CR calendar days
    const from = crDayStartUtc(sel.dateFrom).toISOString()
    const to   = crDayEndUtc(sel.dateTo).toISOString()
    const resp = await ocsApi.timeline(sel.zoneId, from, to)

    // Detect API-level errors (non-array body = auth error or server error)
    if (!Array.isArray(resp.data)) {
      const msg = resp.data?.error || resp.data?.message || t('ocs.errorGeneric')
      setHelper('ocs.errorCamera', { msg }, true)
      return
    }

    daySegs.value = resp.data
    if (!daySegs.value.length) {
      setHelper('ocs.noRecordingsDate')
      return
    }

    const blocks = buildBlocks(sel.dateFrom, sel.dateTo)
    blockAvail.value = calcAvailability(blocks, daySegs.value)
    timeBlocks.value = blocks

    const withVideo = Object.values(blockAvail.value).filter(b => b.count > 0).length
    const totalMin  = Math.round(Object.values(blockAvail.value).reduce((s, b) => s + b.seconds, 0) / 60)
    setHelper(
      withVideo ? 'ocs.selectBlockAvailable' : 'ocs.noRecordingsDate',
      withVideo ? { count: withVideo, minutes: totalMin } : {}
    )
  } catch (err) {
    const status = err?.response?.status
    if (status === 401) setHelper('ocs.errorApiKey401', {}, true)
    else if (status === 404) setHelper('ocs.errorZoneNotFound', {}, true)
    else setHelper('ocs.errorConnect', { code: err?.message ?? status ?? t('ocs.unknown') }, true)
  } finally {
    loading.dayAvailability = false
  }
}

function onBlockChange() {
  resetPlayer()
  if (sel.block) loadTimeline()
}

async function loadTimeline() {
  if (!sel.zoneId || !sel.block) return
  const blk = timeBlocks.value.find(b => b.key === sel.block)
  if (!blk) return

  loading.timeline = true
  segments.value = []; activeIdx.value = -1

  try {
    const resp = await ocsApi.timeline(sel.zoneId, blk.startIso, blk.endIso)

    if (!Array.isArray(resp.data)) {
      const apiMsg = resp.data?.error || resp.data?.message
      statusMsg.value = apiMsg || t('ocs.errorGeneric')
      setHelper(apiMsg ? 'ocs.errorCamera' : 'ocs.errorGeneric', apiMsg ? { msg: apiMsg } : {}, true)
      return
    }

    segments.value = resp.data
    if (segments.value.length) {
      playSegment(segments.value[0], 0, 0)
      statusMsg.value = t('ocs.recordingsFound', {
        count: segments.value.length,
        from:  fmtTime(blk.startIso),
        to:    fmtTime(blk.endIso),
      })
    } else {
      statusMsg.value = t('ocs.noSegmentsForBlock')
    }
  } catch (err) {
    const status = err?.response?.status
    statusMsg.value = status === 401
      ? t('ocs.errorApiKeyShort')
      : t('ocs.errorCode', { code: err?.message ?? status ?? t('ocs.unknown') })
  } finally {
    loading.timeline = false
  }
}

function playSegment(seg, offset, idx) {
  activeIdx.value    = idx
  currentLabel.value = `${fmtTime(seg.start)} – ${fmtTime(seg.end)}`
  offsetLabel.value  = offset > 0 ? `${Math.round(offset)}s` : ''

  // Set active slot → selected segment; inactive slot → next segment (preload)
  const nextSeg = segments.value[idx + 1]
  if (activeSlot.value === 0) {
    srcA.value = seg.url
    srcB.value = nextSeg?.url ?? null
  } else {
    srcB.value = seg.url
    srcA.value = nextSeg?.url ?? null
  }

  // After Vue propagates the new srcs: play active, silence preload, arm watcher
  nextTick(() => {
    const ap = activeSlot.value === 0 ? playerA.value : playerB.value
    const pp = activeSlot.value === 0 ? playerB.value : playerA.value
    silencePlayer(pp)          // preload slot must never bleed audio
    startPlayback(ap, offset)  // start active slot
    startEndWatcher(ap, pp)    // arm end-proximity watcher
    startTimeTracker(ap)       // track cumulative queue time
  })

  // Load comments
  if (sel.zoneId && seg.start) loadSegmentComments(makeSegmentId(sel.zoneId, seg.start))
}

/** Called by @ended on whichever player just finished.
 *
 *  HOW PLAYBACK IS TRIGGERED:
 *  We do NOT call play() here directly — that has always raced Vue's reactive
 *  flush and caused AbortErrors that silently left the video paused.
 *
 *  Instead we increment playTriggerA or playTriggerB.  HlsVideoPlayer watches
 *  that prop with { flush: 'post' }, which means the callback runs only AFTER
 *  Vue has finished patching every DOM attribute for this render cycle.
 *  play() called there never races anything. */
function onSegmentEnded() {
  if (isRecording.value) onRecordEnd()   // finish recording before advancing

  const nextIdx = activeIdx.value + 1
  if (nextIdx >= segments.value.length) return   // playlist finished

  const nextSeg   = segments.value[nextIdx]
  const afterNext = segments.value[nextIdx + 1]
  const newSlot   = 1 - activeSlot.value

  // Silence the player that just ended (direct DOM, instant)
  silencePlayer(activeSlot.value === 0 ? playerA.value : playerB.value)

  // Flip all reactive state in one batch so Vue flushes everything together
  activeSlot.value   = newSlot
  activeIdx.value    = nextIdx
  currentLabel.value = `${fmtTime(nextSeg.start)} – ${fmtTime(nextSeg.end)}`
  offsetLabel.value  = ''

  // Feed the now-idle slot the segment after next so it starts buffering
  if (newSlot === 0) srcB.value = afterNext?.url ?? null
  else               srcA.value = afterNext?.url ?? null

  // Incrementing the trigger for the new active slot schedules a post-flush
  // play() call inside HlsVideoPlayer — guaranteed to run after the DOM settles
  if (newSlot === 0) playTriggerA.value++
  else               playTriggerB.value++

  const ap = newSlot === 0 ? playerA.value : playerB.value
  const pp = newSlot === 0 ? playerB.value : playerA.value
  silencePlayer(pp)            // silence back player immediately
  startEndWatcher(ap, pp)
  startTimeTracker(ap)         // re-arm on the new active player

  if (sel.zoneId && nextSeg.start) loadSegmentComments(makeSegmentId(sel.zoneId, nextSeg.start))
}

// ── Mount / unmount ───────────────────────────────────────────────────────────
onMounted(() => {
  _setupLandscapeListener()
})
onBeforeUnmount(() => {
  _teardownLandscapeListener()
  _unregisterZoom()
  stopEndWatcher?.()
  stopTimeTracker?.()
})

/** Apply URL query params to the filter cascade.
 *  Called once on mount and again whenever route.query changes (same-route nav). */
async function applyQueryParams(q) {
  const bId = q.businessId
  if (!bId) return

  // Ensure the business is in our loaded list — if not, try to fetch it directly
  if (!businesses.value.some(b => b.id === bId)) {
    try {
      const { data } = await businessApi.getById(bId)
      if (data && data.id) {
        businesses.value = [data, ...businesses.value.filter(b => b.id !== data.id)]
      }
    } catch { return }
  }

  if (!businesses.value.some(b => b.id === bId)) return

  sel.businessId = bId
  await onBusinessChange()

  const lId = q.locationId
  if (lId && locations.value.some(l => l.id === lId)) {
    sel.locationId = lId
    await onLocationChange()

    const zId = q.zoneId
    if (zId && zones.value.some(z => z.id === zId)) {
      sel.zoneId = zId
      onZoneChange()

      const date = q.date
      if (date) {
        sel.dateFrom = date
        await onDateChange()

        const blk = q.blk
        if (blk && timeBlocks.value.some(b => b.key === blk)) {
          sel.block = blk
          await loadTimeline()

          // loadTimeline plays segment 0; jump to the shared one if different
          const segIdx = Number(q.seg) || 0
          if (segIdx > 0 && segments.value[segIdx]) {
            playSegment(segments.value[segIdx], 0, segIdx)
          }
        }
      }
    }
  }
}

onMounted(async () => {
  setHelper('ocs.selectBusiness')
  loading.businesses = true
  try {
    // Fetch a generous page so the businessId from a share link is almost always found
    const { data } = await businessApi.getAll({ pageSize: 200 })
    businesses.value = Array.isArray(data) ? data : (data.items ?? [])
  } finally {
    loading.businesses = false
  }

  await applyQueryParams(route.query)
})

// Re-run preselect when query params change without a full remount
// (same-route navigation, e.g. clicking a different business while already on /videos)
watch(
  () => route.query,
  async (newQuery, oldQuery) => {
    // Skip if the businessId didn't actually change (avoid duplicate loads on mount)
    if (newQuery.businessId === oldQuery?.businessId &&
        newQuery.locationId === oldQuery?.locationId &&
        newQuery.zoneId === oldQuery?.zoneId &&
        newQuery.date === oldQuery?.date &&
        newQuery.blk === oldQuery?.blk) return

    // Reset state before applying new params
    sel.businessId = ''; sel.locationId = ''; sel.zoneId = ''
    sel.dateFrom = ''; sel.dateTo = ''; sel.block = ''
    locations.value = []; zones.value = []; timeBlocks.value = []
    blockAvail.value = {}; daySegs.value = []
    resetPlayer()
    setHelper('ocs.selectBusiness')

    if (!newQuery.businessId) return

    // Businesses already loaded; just apply params
    await applyQueryParams(newQuery)
  }
)
</script>

<style scoped>
.ocs-filters {
  display: grid;
  grid-template-columns: 1fr 1fr 1fr 1fr 1fr 110px;
  gap: 12px;
  align-items: end;
  background: var(--bg2, #0d0c18);
  border: 1px solid var(--border, #2d2a43);
  border-radius: 14px;
  padding: 16px 20px 20px;
}

.ocs-field { display: flex; flex-direction: column; gap: 6px; }

.ocs-label {
  color: var(--muted, #827c96);
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.ocs-control {
  width: 100%;
  height: 42px;
  border-radius: 8px;
  border: 1px solid #34324b;
  background: var(--bg3, #171628);
  color: #ede9f8;
  padding: 0 10px;
  font-size: 13px;
  font-weight: 600;
  outline: none;
  min-width: 0;
  /* Strip native iOS/Android date-picker chrome so our styles apply uniformly */
  -webkit-appearance: none;
  appearance: none;
  box-sizing: border-box;
}
.ocs-control:disabled { opacity: .45; cursor: not-allowed; }
.ocs-control:focus    { border-color: var(--purple2, #8b5cf6); box-shadow: 0 0 0 3px rgba(139,92,246,.18); }
.ocs-control option:disabled { color: #5f5a70; }
/* Keep the native date-picker calendar icon visible on iOS */
input[type="date"].ocs-control::-webkit-calendar-picker-indicator {
  filter: invert(0.7);
  cursor: pointer;
}

.ocs-button {
  height: 42px;
  width: 100%;
  border: 0;
  border-radius: 8px;
  background: var(--gold, #f59e0b);
  color: #090711;
  font-size: 13px;
  font-weight: 900;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
}
.ocs-button:disabled { opacity: .45; cursor: not-allowed; }

.ocs-helper       { color: var(--muted, #827c96); font-size: 13px; min-height: 18px; }
.ocs-helper-error { color: #f87171 !important; }

.ocs-stage {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 340px;
  gap: 24px;
  margin-top: 8px;
}

.ocs-player-panel {
  background: var(--bg2, #0d0c18);
  border: 1px solid var(--border, #2d2a43);
  border-radius: 14px;
  overflow: hidden;
}

/* Dual-buffer player wrapper ─────────────────────────────────────────── */
.ocs-player-wrap {
  position: relative;
  width: 100%;
  aspect-ratio: 16 / 9;
  background: #090815;
  overflow: hidden;
  /* pan-x pan-y: tells the browser to handle single-touch panning only.
     Two-finger pinch is NOT a pan gesture, so the browser won't intercept
     it — our touchmove handler (passive:false) can call preventDefault()
     and drive the zoom. Single-touch video controls still work because
     touch-action only affects browser default gestures, not DOM events. */
  touch-action: pan-x pan-y;
}

/* When the CONTAINER is fullscreened the videos fill the whole screen */
.ocs-player-wrap:fullscreen,
.ocs-player-wrap:-webkit-full-screen {
  width: 100vw !important;
  height: 100vh !important;
  aspect-ratio: unset !important;
}

/* ── Fullscreen — both auto-landscape and manual (JS + Teleport) ──────────────
   When isAnyFullscreen is true the playerWrap is teleported to <body> via Vue
   Teleport, so it has NO overflow:hidden ancestor (fixes the iOS Safari WebKit
   bug that clips position:fixed inside overflow:hidden+border-radius parents).
   The placeholder div keeps the panel the correct size while the wrap is away. */
.ocs-player-placeholder {
  width: 100%;
  aspect-ratio: 16 / 9;
}

.ocs-player-fs {
  position: fixed !important;
  top: 0 !important; left: 0 !important;
  width: 100vw !important; height: 100dvh !important;
  aspect-ratio: unset !important;
  border-radius: 0 !important;
  z-index: 10000 !important;
  background: #000 !important;
}

.ocs-player-fs .ocs-fs-btn { opacity: 1 !important; }

/* Zoom/pan layer fills the player frame.
   touch-action is intentionally left at default so that single-touch events
   reach the video controls; pinch is captured by our JS handler. */
.ocs-panzoom {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  transform-origin: center center;
  will-change: transform;
}

/* Custom fullscreen toggle button */
.ocs-fs-btn {
  position: absolute;
  bottom: 10px;
  right: 10px;
  z-index: 10;
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(0, 0, 0, .55);
  border: none;
  border-radius: 4px;
  color: #fff;
  font-size: 15px;
  cursor: pointer;
  opacity: 0;
  transition: opacity .15s;
}
.ocs-player-wrap:hover .ocs-fs-btn,
.ocs-player-wrap:fullscreen .ocs-fs-btn,
.ocs-player-wrap:-webkit-full-screen .ocs-fs-btn {
  opacity: 1;
}
/* Always show fullscreen button on touch devices (no hover state) */
@media (hover: none) {
  .ocs-fs-btn { opacity: 1; }
}

/* Zoom reset button — top-left corner, always visible when zoomed */
.ocs-zoom-reset-btn {
  position: absolute;
  top: 10px;
  left: 10px;
  z-index: 10;
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(0, 0, 0, .65);
  border: 1px solid rgba(255,255,255,.2);
  border-radius: 4px;
  color: #fff;
  font-size: 15px;
  cursor: pointer;
  transition: background .15s;
}
.ocs-zoom-reset-btn:hover { background: rgba(240,165,0,.5); }

/* ── Zoom button column ───────────────────────────────────────────────────── */
.ocs-zoom-col {
  position: absolute;
  right: 10px;
  top: 50%;
  transform: translateY(-50%);
  z-index: 10;
  display: flex;
  flex-direction: column;
  gap: 2px;
  opacity: 0;
  transition: opacity .15s;
}
.ocs-player-wrap:hover .ocs-zoom-col { opacity: 1; }
@media (hover: none) { .ocs-zoom-col { opacity: 1; } }

.ocs-zoom-btn {
  min-width: 32px;
  min-height: 40px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(0,0,0,.65);
  border: 1px solid rgba(255,255,255,.18);
  border-radius: 6px;
  color: #fff;
  font-size: 17px;
  font-weight: 700;
  cursor: pointer;
  line-height: 1;
  padding: 0 6px;
  transition: background .15s;
  user-select: none;
}
.ocs-zoom-btn-1x { font-size: 11px; min-height: 28px; letter-spacing: .5px; }
.ocs-zoom-btn:disabled { opacity: .3; cursor: not-allowed; }
.ocs-zoom-btn.active { color: var(--gold, #f0a500); border-color: rgba(240,165,0,.5); }
.ocs-zoom-btn:not(:disabled):hover { background: rgba(240,165,0,.35); }
.ocs-zoom-btn:focus-visible { outline: 2px solid var(--gold, #f0a500); outline-offset: 2px; }

/* ── Minimap ─────────────────────────────────────────────────────────────── */
.ocs-minimap {
  position: absolute;
  bottom: 54px;
  left: 10px;
  width: 80px;
  height: 45px;
  background: rgba(0,0,0,.55);
  border: 1px solid rgba(255,255,255,.25);
  border-radius: 4px;
  z-index: 10;
  overflow: hidden;
  pointer-events: none;
}
.ocs-minimap-rect {
  position: absolute;
  border: 1.5px solid rgba(240,165,0,.9);
  background: rgba(240,165,0,.15);
  box-sizing: border-box;
}

/* ── Zoom level indicator ────────────────────────────────────────────────── */
.ocs-zoom-indicator {
  position: absolute;
  top: 12px;
  left: 50%;
  transform: translateX(-50%);
  background: rgba(0,0,0,.72);
  color: #fff;
  font-size: 13px;
  font-weight: 700;
  padding: 3px 10px;
  border-radius: 20px;
  z-index: 11;
  pointer-events: none;
  letter-spacing: .5px;
  white-space: nowrap;
}

@media (prefers-reduced-motion: reduce) {
  .ocs-zoom-col,
  .ocs-zoom-btn,
  .ocs-zoom-indicator { transition: none !important; }
}

/* Both video elements fill the same frame */
.ocs-video-front,
.ocs-video-back {
  position: absolute;
  top: 0; left: 0;
  width: 100%;
  height: 100%;
  display: block;
  background: #090815;
}

/* Front = playing, fully visible */
.ocs-video-front {
  z-index: 2;
  opacity: 1;
}

/* Back = silently preloading, invisible but actively buffering */
.ocs-video-back {
  z-index: 1;
  opacity: 0;
  pointer-events: none;
}

.ocs-now {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  padding: 10px 14px;
  color: var(--muted, #827c96);
  font-size: 12px;
  border-top: 1px solid var(--border, #2d2a43);
}

.ocs-queue-timer {
  font-variant-numeric: tabular-nums;
  font-weight: 600;
  font-size: 13px;
  color: #fff;
  letter-spacing: .3px;
  white-space: nowrap;
}

/* ── Share button ───────────────────────────────────────────────────────── */
.ocs-share-inline-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 28px;
  height: 28px;
  border-radius: 6px;
  border: 1px solid #34324b;
  background: var(--bg3, #171628);
  color: var(--gold, #f59e0b);
  font-size: 13px;
  cursor: pointer;
  flex-shrink: 0;
  transition: background .12s;
}
.ocs-share-inline-btn:hover { background: rgba(139,92,246,.25); }

/* ── Hold-to-record button ──────────────────────────────────────────────── */
.ocs-rec-inline-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 28px;
  padding: 0 10px 0 8px;
  border-radius: 20px;
  border: 1.5px solid #ef4444;
  background: rgba(239,68,68,.12);
  color: #ef4444;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  user-select: none;
  touch-action: none;      /* prevents scroll interfering with hold gesture */
  transition: background .12s, border-color .12s;
  flex-shrink: 0;
}
.ocs-rec-inline-btn:hover { background: rgba(239,68,68,.22); }

.ocs-rec-inline-active {
  background: rgba(239,68,68,.28) !important;
  border-color: #ef4444 !important;
  color: #ff6b6b !important;
}

.ocs-rec-inline-dot {
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background: #ef4444;
  flex-shrink: 0;
  display: block;
}
.ocs-rec-inline-active .ocs-rec-inline-dot {
  animation: ocs-dot-pulse 0.8s ease-in-out infinite;
}
@keyframes ocs-dot-pulse {
  0%, 100% { transform: scale(1);   opacity: 1; }
  50%       { transform: scale(1.4); opacity: .6; }
}

.ocs-rec-inline-label {
  white-space: nowrap;
  font-size: 11px;
}

.ocs-timeline-wrap { padding: 12px 14px 14px; border-top: 1px solid var(--border, #2d2a43); }

.ocs-timeline {
  position: relative;
  height: 48px;
  border-radius: 8px;
  background: #0a0914;
  border: 1px solid var(--border, #2d2a43);
  overflow: hidden;
}

.ocs-seg-bar {
  position: absolute;
  top: 0;
  height: 100%;
  background: linear-gradient(180deg, #a78bfa, #7c3aed);
  border-right: 1px solid rgba(255,255,255,.3);
  cursor: pointer;
  transition: background .15s;
}
.ocs-seg-bar:hover,
.ocs-seg-bar.ocs-seg-active { background: linear-gradient(180deg, #fbbf24, #f59e0b); }

.ocs-gap-note { margin-top: 8px; color: var(--muted, #827c96); font-size: 12px; }
.ocs-status   { margin-top: 4px; color: var(--muted, #827c96); font-size: 12px; }

.ocs-side-panel {
  background: var(--bg2, #0d0c18);
  border: 1px solid var(--border, #2d2a43);
  border-radius: 14px;
  overflow: hidden;
  max-height: 680px;
  overflow-y: auto;
}

.ocs-side-title {
  padding: 12px 14px;
  border-bottom: 1px solid var(--border, #2d2a43);
  font-weight: 800;
  font-size: 13px;
  color: #fff;
  position: sticky;
  top: 0;
  background: var(--bg2, #0d0c18);
  z-index: 1;
}

.ocs-empty { padding: 16px 14px; color: var(--muted, #827c96); font-size: 13px; }

.ocs-row {
  display: grid;
  grid-template-columns: 96px 1fr;
  gap: 10px;
  padding: 10px 14px;
  border-bottom: 1px solid var(--border, #2d2a43);
  cursor: pointer;
  transition: background .15s;
}
.ocs-row:hover  { background: rgba(255,255,255,.04); }
.ocs-row-active { background: rgba(124,58,237,.12); }

.ocs-thumb {
  width: 96px;
  height: 54px;
  border-radius: 6px;
  object-fit: cover;
  background: #1b1a2e;
  display: block;
}

.ocs-row-title { font-size: 13px; font-weight: 800; color: #fff; margin-bottom: 4px; }
.ocs-row-meta  { color: var(--muted, #827c96); font-size: 12px; line-height: 1.4; }

@media (max-width: 1200px) {
  .ocs-filters { grid-template-columns: repeat(4, 1fr); }
}
@media (max-width: 900px) {
  .ocs-filters { grid-template-columns: repeat(2, 1fr); }
  .ocs-stage   { grid-template-columns: 1fr; }
  .ocs-side-panel { max-height: 400px; }
}
@media (max-width: 480px) {
  .ocs-filters { grid-template-columns: 1fr; }
}


/* ── Share modal ────────────────────────────────────────────────────────── */
.ocs-share-overlay {
  position: fixed;
  inset: 0;
  z-index: 9999;
  background: rgba(0,0,0,.6);
  display: flex;
  align-items: flex-end;
  justify-content: center;
  padding-bottom: env(safe-area-inset-bottom, 0);
}
.ocs-share-sheet {
  background: #fff;
  border-radius: 20px 20px 0 0;
  padding: 24px 20px 32px;
  width: 100%;
  max-width: 480px;
  display: flex;
  flex-direction: column;
  gap: 12px;
  position: relative;
  animation: ocs-sheet-up .2s ease;
}
@keyframes ocs-sheet-up {
  from { transform: translateY(100%); }
  to   { transform: translateY(0); }
}
.ocs-share-close {
  position: absolute;
  top: 16px; right: 16px;
  background: #f0f0f5;
  border: none;
  border-radius: 50%;
  width: 32px; height: 32px;
  display: flex; align-items: center; justify-content: center;
  cursor: pointer;
  color: #555;
  font-size: 14px;
}
.ocs-share-icon {
  text-align: center;
  font-size: 2.2rem;
  line-height: 1;
}
.ocs-share-title {
  text-align: center;
  font-size: 1.15rem;
  font-weight: 800;
  color: #1a1a2e;
  margin: 0 0 4px;
}
.ocs-share-btn {
  width: 100%;
  padding: 14px 16px;
  border-radius: 50px;
  border: 1.5px solid #d0cde0;
  background: #fff;
  color: #1a1a2e;
  font-size: .95rem;
  font-weight: 600;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  transition: background .12s;
}
.ocs-share-btn:hover { background: #f5f3ff; }
.ocs-share-wa {
  background: #25d366;
  border-color: #25d366;
  color: #fff;
}
.ocs-share-wa:hover { background: #1ebe5d; }

/* ── Comments ───────────────────────────────────────────────────────────── */
.ocs-comments {
  border-top: 1px solid var(--border, #2d2a43);
  padding: 14px 14px 18px;
}
.ocs-comments-title {
  font-weight: 800; font-size: 13px; color: #fff;
  margin-bottom: 12px;
}
.ocs-comment-form {
  display: flex; gap: 8px; margin-bottom: 14px;
}
.ocs-comment-input { flex: 1; height: 38px; }
.ocs-comment-btn {
  width: 38px; height: 38px; padding: 0;
  display: flex; align-items: center; justify-content: center;
  flex-shrink: 0;
}
.ocs-comment-login {
  font-size: 12px; margin-bottom: 12px;
  padding: 8px 12px;
  background: var(--bg3, #171628);
  border-radius: 8px;
  border: 1px solid var(--border, #2d2a43);
}
.ocs-comment-list { display: flex; flex-direction: column; gap: 12px; }
.ocs-comment-row  { display: flex; gap: 10px; align-items: flex-start; }
.ocs-comment-avatar {
  width: 30px; height: 30px; border-radius: 50%; flex-shrink: 0;
  background: var(--videx-gradient, #7c3aed);
  display: flex; align-items: center; justify-content: center;
  font-size: .75rem; font-weight: 700; color: #fff;
}
.ocs-comment-meta {
  display: flex; align-items: center; gap: 8px; margin-bottom: 2px;
}
.ocs-comment-name { font-size: 12px; font-weight: 700; color: #fff; }
.ocs-comment-time { font-size: 11px; color: var(--muted, #827c96); }
.ocs-comment-body {
  font-size: 12px; color: #ccc; margin: 0; white-space: pre-wrap;
}
.ocs-comment-gif {
  max-width: 200px;
  max-height: 150px;
  border-radius: 8px;
  margin-top: 4px;
  display: block;
}

/* ── Emoji / GIF picker integration ─────────────────────────────────────── */
.ocs-comment-input-wrap {
  position: relative;
  display: flex;
  align-items: center;
  flex: 1;
  gap: 4px;
}

.ocs-picker-btn {
  flex-shrink: 0;
  width: 30px;
  height: 38px;
  border: 1px solid #34324b;
  border-radius: 8px;
  background: var(--bg3, #171628);
  cursor: pointer;
  font-size: 1rem;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: background .12s;
  padding: 0;
}
.ocs-picker-btn:hover { background: rgba(139,92,246,.25); }

.ocs-gif-btn {
  font-size: 10px;
  font-weight: 900;
  color: var(--gold, #f59e0b);
  letter-spacing: .5px;
}

.ocs-picker-popup {
  position: absolute;
  bottom: calc(100% + 6px);
  left: 0;
  z-index: 200;
}
.ocs-gif-popup { left: auto; right: 0; }
</style>
