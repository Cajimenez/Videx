<template>
  <div class="filter-bar mb-4">
    <div class="row g-3 align-items-end">
      <!-- Search -->
      <div class="col-12 col-md-3">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.searchLabel') }}</label>
        <div class="input-group">
          <span class="input-group-text bg-light border-end-0">
            <i class="bi bi-search text-muted"></i>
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
        <select class="form-select" v-model="filters.storeLocationId" @change="emitFilters"
          :disabled="!filters.businessId">
          <option value="">{{ $t('video.filters.allLocations') }}</option>
          <option v-for="l in locations" :key="l.id" :value="l.id">{{ l.name }}</option>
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

      <!-- Clear -->
      <div class="col-12 col-md-1">
        <button class="btn btn-outline-secondary w-100" @click="clearFilters" :title="$t('video.filters.clear')">
          <i class="bi bi-x-lg"></i>
        </button>
      </div>
    </div>

    <!-- Active filter chips -->
    <div class="d-flex flex-wrap gap-2 mt-3" v-if="activeChips.length">
      <span v-for="chip in activeChips" :key="chip.key"
        class="badge rounded-pill bg-primary bg-opacity-10 text-primary px-3 py-2 d-flex align-items-center gap-1">
        {{ chip.label }}
        <button class="btn-close btn-close-sm ms-1" style="font-size:.6rem" @click="removeFilter(chip.key)"></button>
      </span>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref, computed, onMounted } from 'vue'
import { businessApi } from '@/api/businesses'
import { locationApi } from '@/api/locations'
import { useI18n } from 'vue-i18n'

const emit = defineEmits(['filter'])
const { t } = useI18n()

const businesses = ref([])
const locations = ref([])

const filters = reactive({
  searchTerm: '',
  businessId: '',
  storeLocationId: '',
  dateFrom: '',
  dateTo: '',
})

onMounted(async () => {
  try {
    const { data } = await businessApi.getAll({ pageSize: 100 })
    businesses.value = data.items || data
  } catch { /* silent */ }
})

async function onBusinessChange() {
  filters.storeLocationId = ''
  locations.value = []
  if (filters.businessId) {
    try {
      const { data } = await locationApi.getByBusiness(filters.businessId)
      locations.value = data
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
  if (filters.dateFrom) chips.push({ key: 'dateFrom', label: `From ${filters.dateFrom}` })
  if (filters.dateTo) chips.push({ key: 'dateTo', label: `To ${filters.dateTo}` })
  return chips
})

function removeFilter(key) {
  filters[key] = ''
  if (key === 'businessId') {
    filters.storeLocationId = ''
    locations.value = []
  }
  emitFilters()
}

function emitFilters() {
  const params = {}
  if (filters.searchTerm) params.searchTerm = filters.searchTerm
  if (filters.businessId) params.businessId = filters.businessId
  if (filters.storeLocationId) params.storeLocationId = filters.storeLocationId
  if (filters.dateFrom) params.dateFrom = filters.dateFrom
  if (filters.dateTo) params.dateTo = filters.dateTo
  emit('filter', params)
}

function clearFilters() {
  Object.keys(filters).forEach(k => filters[k] = '')
  locations.value = []
  emit('filter', {})
}
</script>
