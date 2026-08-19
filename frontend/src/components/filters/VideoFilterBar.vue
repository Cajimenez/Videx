<template>
  <div class="filter-bar mb-4">
    <div class="row g-3 align-items-end">
      <!-- Search -->
      <div class="col-12 col-md-3">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.searchLabel') }}</label>
        <div class="input-group">
          <span class="input-group-text">
            <i class="bi bi-search"></i>
          </span>
          <input type="text" class="form-control border-start-0 ps-0"
            :placeholder="$t('video.filters.search')"
            v-model="filters.searchTerm" @input="emitFilters" />
        </div>
      </div>

      <!-- Business -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.businessLabel') }}</label>
        <select class="form-select" v-model="filters.businessId" @change="onBusinessChange">
          <option value="">{{ $t('video.filters.allBusinesses') }}</option>
          <option v-for="b in businesses" :key="b.id" :value="b.id">{{ b.name }}</option>
        </select>
      </div>

      <!-- Location -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.locationLabel') }}</label>
        <select class="form-select" v-model="filters.storeLocationId" @change="onLocationChange"
          :disabled="!filters.businessId">
          <option value="">{{ $t('video.filters.allLocations') }}</option>
          <option v-for="l in locations" :key="l.id" :value="l.id">{{ l.name }}</option>
        </select>
      </div>

      <!-- Zone -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.zoneLabel') }}</label>
        <select class="form-select" v-model="filters.zoneId" @change="emitFilters"
          :disabled="!filters.storeLocationId">
          <option value="">{{ $t('video.filters.allZones') }}</option>
          <option v-for="z in zones" :key="z.id" :value="z.id">{{ z.name }}</option>
        </select>
      </div>

      <!-- Date from -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.dateFromLabel') }}</label>
        <input type="date" class="form-control" v-model="filters.dateFrom" @change="emitFilters" />
      </div>

      <!-- Date to -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.dateToLabel') }}</label>
        <input type="date" class="form-control" v-model="filters.dateTo" @change="emitFilters" />
      </div>

      <!-- Time from -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.timeFromLabel') }}</label>
        <input type="time" class="form-control" v-model="filters.timeFrom" @change="emitFilters" />
      </div>

      <!-- Time to -->
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.timeToLabel') }}</label>
        <input type="time" class="form-control" v-model="filters.timeTo" @change="emitFilters" />
      </div>

      <!-- Clear -->
      <div class="col-12 col-md-1">
        <button class="btn w-100 btn-outline-secondary" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);" @click="clearFilters" :title="$t('video.filters.clear')">
          <i class="bi bi-x-lg"></i>
        </button>
      </div>
    </div>

    <!-- Active filter chips -->
    <div class="d-flex flex-wrap gap-2 mt-3" v-if="activeChips.length">
      <span v-for="chip in activeChips" :key="chip.key"
        class="filter-chip d-flex align-items-center gap-1 px-3 py-1 rounded-pill">
        {{ chip.label }}
        <button class="chip-close" @click="removeFilter(chip.key)"><i class="bi bi-x"></i></button>
      </span>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref, computed, onMounted } from 'vue'
import { businessApi } from '@/api/businesses'
import { locationApi } from '@/api/locations'
import { zoneApi } from '@/api/zones'
import { useI18n } from 'vue-i18n'

const emit = defineEmits(['filter'])
const { t } = useI18n()

const businesses = ref([])
const locations = ref([])
const zones = ref([])

const filters = reactive({
  searchTerm: '',
  businessId: '',
  storeLocationId: '',
  zoneId: '',
  dateFrom: '',
  dateTo: '',
  timeFrom: '',
  timeTo: '',
})

onMounted(async () => {
  try {
    const { data } = await businessApi.getAll({ pageSize: 100 })
    businesses.value = data.items || data
  } catch { /* silent */ }
})

async function onBusinessChange() {
  filters.storeLocationId = ''
  filters.zoneId = ''
  locations.value = []
  zones.value = []
  if (filters.businessId) {
    try {
      const { data } = await locationApi.getByBusiness(filters.businessId)
      locations.value = data
    } catch { /* silent */ }
  }
  emitFilters()
}

async function onLocationChange() {
  filters.zoneId = ''
  zones.value = []
  if (filters.storeLocationId) {
    try {
      const { data } = await zoneApi.getByLocation(filters.storeLocationId)
      zones.value = data
    } catch { /* silent */ }
  }
  emitFilters()
}

const activeChips = computed(() => {
  const chips = []
  if (filters.searchTerm) chips.push({ key: 'searchTerm', label: `"${filters.searchTerm}"` })
  if (filters.businessId) {
    const biz = businesses.value.find(b => b.id === filters.businessId)
    if (biz) chips.push({ key: 'businessId', label: biz.name })
  }
  if (filters.storeLocationId) {
    const loc = locations.value.find(l => l.id === filters.storeLocationId)
    if (loc) chips.push({ key: 'storeLocationId', label: loc.name })
  }
  if (filters.zoneId) {
    const zone = zones.value.find(z => z.id === filters.zoneId)
    if (zone) chips.push({ key: 'zoneId', label: `📷 ${zone.name}` })
  }
  if (filters.dateFrom) chips.push({ key: 'dateFrom', label: `From ${filters.dateFrom}` })
  if (filters.dateTo)   chips.push({ key: 'dateTo',   label: `To ${filters.dateTo}` })
  if (filters.timeFrom) chips.push({ key: 'timeFrom', label: `⏰ From ${filters.timeFrom}` })
  if (filters.timeTo)   chips.push({ key: 'timeTo',   label: `⏰ To ${filters.timeTo}` })
  return chips
})

function removeFilter(key) {
  filters[key] = ''
  if (key === 'businessId') {
    filters.storeLocationId = ''
    filters.zoneId = ''
    locations.value = []
    zones.value = []
  }
  if (key === 'storeLocationId') {
    filters.zoneId = ''
    zones.value = []
  }
  emitFilters()
}

function emitFilters() {
  const params = {}
  if (filters.searchTerm) params.searchTerm = filters.searchTerm
  if (filters.businessId) params.businessId = filters.businessId
  if (filters.storeLocationId) params.storeLocationId = filters.storeLocationId
  if (filters.zoneId) params.zoneId = filters.zoneId
  if (filters.dateFrom) params.dateFrom = filters.dateFrom
  if (filters.dateTo)   params.dateTo   = filters.dateTo
  // Send time as "HH:mm" — .NET TimeSpan parses "11:00" as 11 hours, which is correct
  if (filters.timeFrom) params.timeFrom = filters.timeFrom
  if (filters.timeTo)   params.timeTo   = filters.timeTo
  emit('filter', params)
}

function clearFilters() {
  Object.keys(filters).forEach(k => filters[k] = '')
  locations.value = []
  zones.value = []
  emit('filter', {})
}
</script>

<style scoped>
.filter-chip {
  background: rgba(240,165,0,.1);
  border: 1px solid rgba(240,165,0,.25);
  color: var(--gold);
  font-size: .8rem; font-weight: 600;
}
.chip-close {
  background: none; border: none; padding: 0;
  color: var(--gold); line-height: 1; cursor: pointer;
  opacity: .7;
}
.chip-close:hover { opacity: 1; }
</style>
