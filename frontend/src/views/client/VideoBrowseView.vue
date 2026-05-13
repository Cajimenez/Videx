<template>
  <div class="container-fluid px-3 px-md-4 py-4">

    <!-- Page header -->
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
          <option v-for="z in cameraZones" :key="z.id" :value="z.id">{{ z.name }}</option>
        </select>
      </div>

      <!-- Date -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('video.filters.dateFromLabel') }}</label>
        <input type="date" class="ocs-control" v-model="sel.date"
          @change="onDateChange" :disabled="!sel.zoneId"
          style="color-scheme:dark;" />
      </div>

      <!-- Time block -->
      <div class="ocs-field">
        <label class="ocs-label">{{ $t('ocs.timeBlock') }}</label>
        <select class="ocs-control" v-model="sel.block" @change="onBlockChange"
          :disabled="!timeBlocks.length || loading.dayAvailability">
          <option value="">{{ $t('ocs.chooseTimeBlock') }}</option>
          <option
            v-for="blk in timeBlocks" :key="blk.start"
            :value="blk.start"
            :disabled="!(blockAvail[blk.start]?.count > 0)"
          >
            {{ blk.start }} – {{ blk.end }}
            <template v-if="blockAvail[blk.start]?.count > 0">
              &nbsp;({{ blockAvail[blk.start].count }})
            </template>
          </option>
        </select>
      </div>

      <!-- Search button -->
      <div class="ocs-field">
        <label class="ocs-label">&nbsp;</label>
        <button class="ocs-button" @click="loadTimeline"
          :disabled="!sel.block || loading.timeline">
          <span v-if="loading.timeline" class="spinner-border spinner-border-sm me-1"></span>
          {{ $t('ocs.search') }}
        </button>
      </div>

    </div>

    <!-- Helper message -->
    <p v-if="helperMsg" class="ocs-helper">{{ helperMsg }}</p>

    <!-- ── Stage: player + segments ──────────────────────────────────────── -->
    <div v-if="stageVisible" class="ocs-stage">

      <!-- Left: video player + timeline bar -->
      <div class="ocs-player-panel">
        <video ref="videoEl" class="ocs-video" controls playsinline></video>

        <div class="ocs-now">
          <span>{{ currentLabel || $t('ocs.noSegmentSelected') }}</span>
          <span v-if="offsetLabel">{{ $t('ocs.offset') }}: {{ offsetLabel }}</span>
        </div>

        <!-- Graphical timeline bar -->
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
      </div>

      <!-- Right: segments list -->
      <div class="ocs-side-panel">
        <div class="ocs-side-title">{{ $t('ocs.segments') }}</div>

        <div v-if="loading.timeline" class="ocs-empty">
          <span class="spinner-border spinner-border-sm me-1"></span>{{ $t('common.loading') }}
        </div>
        <div v-else-if="!segments.length" class="ocs-empty">
          {{ $t('ocs.noSegmentsForBlock') }}
        </div>
        <div
          v-else
          v-for="(seg, i) in segments" :key="i"
          class="ocs-row"
          :class="{ 'ocs-row-active': activeIdx === i }"
          @click="playSegment(seg, 0, i)"
        >
          <img :src="seg.thumb || ''" :alt="`Segment ${i + 1}`" class="ocs-thumb"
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

    <!-- Empty state before any selection -->
    <div v-else-if="!loading.businesses" class="text-center py-5 text-muted">
      <i class="bi bi-camera-video display-4"></i>
      <p class="mt-3">{{ $t('ocs.selectToStart') }}</p>
    </div>

  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { businessApi } from '@/api/businesses'
import { locationApi } from '@/api/locations'
import { zoneApi }     from '@/api/zones'
import { ocsApi }      from '@/api/ocs'

const { t } = useI18n()

// ── Refs ──────────────────────────────────────────────────────────────────────
const videoEl = ref(null)

// ── State ─────────────────────────────────────────────────────────────────────
const businesses  = ref([])
const locations   = ref([])
const zones       = ref([])     // all zones for selected location
const daySegs     = ref([])     // full-day segment list (raw from /timeline)
const segments    = ref([])     // segments for selected 30-min block
const timeBlocks  = ref([])     // 48 × 30-min blocks
const blockAvail  = ref({})     // start → { count, seconds }
const activeIdx   = ref(-1)
const currentLabel = ref('')
const offsetLabel  = ref('')
const helperMsg   = ref('')
const statusMsg   = ref('')

const loading = reactive({
  businesses:      false,
  locations:       false,
  zones:           false,
  dayAvailability: false,
  timeline:        false,
})

const sel = reactive({
  businessId: '',
  locationId: '',
  zoneId:     '',
  date:       '',
  block:      '',
})

// ── Computed ──────────────────────────────────────────────────────────────────
const cameraZones = computed(() => zones.value.filter(z => z.cameraSlug))

const selectedZoneName = computed(() => {
  const z = zones.value.find(z => z.id === sel.zoneId)
  return z ? z.name : ''
})

const stageVisible = computed(() => segments.value.length > 0 || loading.timeline)

// ── Helpers ───────────────────────────────────────────────────────────────────
function fmtTime(iso) {
  return new Date(iso).toISOString().slice(11, 19)
}

function buildBlocks() {
  const out = []
  for (let h = 0; h < 24; h++) {
    for (const m of [0, 30]) {
      const start = `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`
      const d = new Date(`2000-01-01T${start}:00Z`)
      d.setUTCMinutes(d.getUTCMinutes() + 30)
      out.push({ start, end: d.toISOString().slice(11, 16) })
    }
  }
  return out
}

function calcAvailability(date, segs) {
  const avail = {}
  for (const blk of buildBlocks()) {
    const blkStart = new Date(`${date}T${blk.start}:00Z`).getTime()
    const blkEnd   = blkStart + 30 * 60 * 1000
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
    avail[blk.start] = { count: overlapping.length, seconds }
  }
  return avail
}

function segStyle(seg) {
  if (!sel.block) return {}
  const rangeStart = new Date(`${sel.date}T${sel.block}:00Z`).getTime()
  const d = new Date(rangeStart)
  d.setUTCMinutes(d.getUTCMinutes() + 30)
  const rangeEnd = d.getTime()
  const total = Math.max(1, rangeEnd - rangeStart)
  const s0 = new Date(seg.start).getTime()
  const s1 = new Date(seg.end).getTime()
  const left  = Math.max(0, ((s0 - rangeStart) / total) * 100)
  const width = Math.max(0.25, ((s1 - s0) / total) * 100)
  return { left: `${left}%`, width: `${width}%` }
}

function resetPlayer(msg = '') {
  segments.value = []
  activeIdx.value = -1
  currentLabel.value = ''
  offsetLabel.value  = ''
  statusMsg.value    = ''
  if (videoEl.value) videoEl.value.removeAttribute('src')
  if (msg) helperMsg.value = msg
}

// ── Event handlers ────────────────────────────────────────────────────────────
async function onBusinessChange() {
  sel.locationId = ''
  sel.zoneId     = ''
  sel.date       = ''
  sel.block      = ''
  locations.value = []
  zones.value    = []
  timeBlocks.value = []
  blockAvail.value = {}
  daySegs.value  = []
  resetPlayer()

  if (!sel.businessId) {
    helperMsg.value = t('ocs.selectBusiness')
    return
  }
  helperMsg.value = t('ocs.selectLocation')
  loading.locations = true
  try {
    const { data } = await locationApi.getByBusiness(sel.businessId)
    locations.value = data
  } finally {
    loading.locations = false
  }
}

async function onLocationChange() {
  sel.zoneId  = ''
  sel.date    = ''
  sel.block   = ''
  zones.value = []
  timeBlocks.value = []
  blockAvail.value = {}
  daySegs.value  = []
  resetPlayer()

  if (!sel.locationId) {
    helperMsg.value = t('ocs.selectLocation')
    return
  }
  helperMsg.value = t('ocs.selectCamera')
  loading.zones = true
  try {
    const { data } = await zoneApi.getByLocation(sel.locationId)
    zones.value = data
    if (!data.some(z => z.cameraSlug)) {
      helperMsg.value = t('ocs.noCameraZones')
    }
  } finally {
    loading.zones = false
  }
}

function onZoneChange() {
  sel.date  = ''
  sel.block = ''
  timeBlocks.value = []
  blockAvail.value = {}
  daySegs.value  = []
  resetPlayer()
  if (!sel.zoneId) {
    helperMsg.value = t('ocs.selectCamera')
    return
  }
  helperMsg.value = t('ocs.selectDate')
}

async function onDateChange() {
  sel.block = ''
  timeBlocks.value = []
  blockAvail.value = {}
  daySegs.value  = []
  resetPlayer()

  if (!sel.zoneId || !sel.date) return

  helperMsg.value = t('ocs.loadingAvailability')
  loading.dayAvailability = true
  try {
    const from = `${sel.date}T00:00:00Z`
    const to   = `${sel.date}T23:59:59Z`
    const { data } = await ocsApi.timeline(sel.zoneId, from, to)
    daySegs.value = Array.isArray(data) ? data : []

    if (!daySegs.value.length) {
      helperMsg.value = t('ocs.noRecordingsDate')
      timeBlocks.value = []
      return
    }

    blockAvail.value = calcAvailability(sel.date, daySegs.value)
    timeBlocks.value = buildBlocks()

    const blocksWithVideo = Object.values(blockAvail.value).filter(b => b.count > 0).length
    const totalMin = Math.round(
      Object.values(blockAvail.value).reduce((s, b) => s + b.seconds, 0) / 60
    )
    helperMsg.value = blocksWithVideo
      ? t('ocs.selectBlock') + ` — ${blocksWithVideo} bloques, ${totalMin} min.`
      : t('ocs.noRecordingsDate')
  } catch {
    helperMsg.value = t('ocs.noRecordingsDate')
  } finally {
    loading.dayAvailability = false
  }
}

function onBlockChange() {
  resetPlayer()
  if (sel.block) loadTimeline()
}

async function loadTimeline() {
  if (!sel.zoneId || !sel.date || !sel.block) return

  loading.timeline = true
  segments.value  = []
  activeIdx.value = -1

  const blkStart = new Date(`${sel.date}T${sel.block}:00Z`)
  const blkEnd   = new Date(blkStart)
  blkEnd.setUTCMinutes(blkEnd.getUTCMinutes() + 30)
  const from = blkStart.toISOString().replace('.000Z', 'Z')
  const to   = blkEnd.toISOString().replace('.000Z', 'Z')

  try {
    const { data } = await ocsApi.timeline(sel.zoneId, from, to)
    segments.value = Array.isArray(data) ? data : []

    if (segments.value.length) {
      playSegment(segments.value[0], 0, 0)
      statusMsg.value = t('ocs.recordingsFound', {
        count: segments.value.length,
        from: fmtTime(from),
        to:   fmtTime(to),
      })
    } else {
      statusMsg.value = t('ocs.noSegmentsForBlock')
      helperMsg.value = t('ocs.noSegmentsForBlock')
    }
  } catch (err) {
    statusMsg.value = err?.message || 'Error loading timeline.'
  } finally {
    loading.timeline = false
  }
}

function playSegment(seg, offset, idx) {
  if (!videoEl.value) return
  activeIdx.value     = idx
  currentLabel.value  = `${fmtTime(seg.start)} – ${fmtTime(seg.end)}`
  offsetLabel.value   = `${Math.round(offset)}s`
  videoEl.value.src   = seg.url
  videoEl.value.onloadedmetadata = () => {
    const safeOffset = Math.max(0, Math.min(offset, videoEl.value.duration || offset))
    videoEl.value.currentTime = safeOffset
    videoEl.value.play().catch(() => {})
  }
}

// ── Mount ─────────────────────────────────────────────────────────────────────
onMounted(async () => {
  helperMsg.value = t('ocs.selectBusiness')
  loading.businesses = true
  try {
    const { data } = await businessApi.getAll()
    // getAll may return paginated { items } or a plain array
    businesses.value = Array.isArray(data) ? data : (data.items ?? [])
  } finally {
    loading.businesses = false
  }
})
</script>

<style scoped>
/* ── Filter bar ──────────────────────────────────────────────────────────── */
.ocs-filters {
  display: grid;
  grid-template-columns: 1fr 1fr 1fr 1fr 1fr 120px;
  gap: 14px;
  align-items: end;
  background: var(--bg2, #0d0c18);
  border: 1px solid var(--border, #2d2a43);
  border-radius: 14px;
  padding: 18px 22px 22px;
}

.ocs-field { display: flex; flex-direction: column; gap: 6px; }

.ocs-label {
  color: var(--muted, #827c96);
  font-size: 13px;
  font-weight: 700;
  white-space: nowrap;
}

.ocs-control {
  width: 100%;
  height: 44px;
  border-radius: 8px;
  border: 1px solid #34324b;
  background: var(--bg3, #171628);
  color: #ede9f8;
  padding: 0 12px;
  font-size: 14px;
  font-weight: 600;
  outline: none;
  min-width: 0;
}
.ocs-control:disabled { opacity: .45; cursor: not-allowed; }
.ocs-control:focus    { border-color: var(--purple2, #8b5cf6); box-shadow: 0 0 0 3px rgba(139,92,246,.18); }
.ocs-control option:disabled { color: #5f5a70; }

.ocs-button {
  height: 44px;
  width: 100%;
  border: 0;
  border-radius: 8px;
  background: var(--gold, #f59e0b);
  color: #090711;
  font-size: 14px;
  font-weight: 900;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
}
.ocs-button:disabled { opacity: .45; cursor: not-allowed; }

/* ── Helper ──────────────────────────────────────────────────────────────── */
.ocs-helper { color: var(--muted, #827c96); font-size: 13px; min-height: 18px; }

/* ── Stage ───────────────────────────────────────────────────────────────── */
.ocs-stage {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 340px;
  gap: 24px;
  margin-top: 8px;
}

/* Player panel */
.ocs-player-panel {
  background: var(--bg2, #0d0c18);
  border: 1px solid var(--border, #2d2a43);
  border-radius: 14px;
  overflow: hidden;
}

.ocs-video {
  width: 100%;
  display: block;
  aspect-ratio: 16 / 9;
  background: #090815;
}

.ocs-now {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 14px;
  color: var(--muted, #827c96);
  font-size: 12px;
  border-top: 1px solid var(--border, #2d2a43);
}

/* Timeline bar */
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

/* Segments sidebar */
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
.ocs-row:hover    { background: rgba(255,255,255,.04); }
.ocs-row-active   { background: rgba(124,58,237,.12); }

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

/* ── Responsive ──────────────────────────────────────────────────────────── */
@media (max-width: 1100px) {
  .ocs-filters {
    grid-template-columns: repeat(3, 1fr);
  }
}

@media (max-width: 768px) {
  .ocs-filters {
    grid-template-columns: 1fr 1fr;
  }
  .ocs-stage {
    grid-template-columns: 1fr;
  }
  .ocs-side-panel {
    max-height: 400px;
  }
}

@media (max-width: 480px) {
  .ocs-filters {
    grid-template-columns: 1fr;
  }
}
</style>
