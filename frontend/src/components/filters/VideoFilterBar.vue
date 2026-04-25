<template>
  <div class="filter-bar">
    <div class="row g-3 align-items-end">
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
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.dateFromLabel') }}</label>
        <input type="date" class="form-control" v-model="filters.dateFrom" @change="emitFilters" />
      </div>
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.dateToLabel') }}</label>
        <input type="date" class="form-control" v-model="filters.dateTo" @change="emitFilters" />
      </div>
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.timeFromLabel') }}</label>
        <input type="time" class="form-control" v-model="filters.timeFrom" @change="emitFilters" />
      </div>
      <div class="col-6 col-md-2">
        <label class="form-label small fw-semibold text-muted">{{ $t('video.filters.cityLabel') }}</label>
        <input type="text" class="form-control" :placeholder="$t('video.filters.anyCity')" v-model="filters.city" @input="emitFilters" />
      </div>
      <div class="col-12 col-md-1">
        <button class="btn btn-outline-secondary w-100" @click="clearFilters" :title="$t('video.filters.clear')">
          <i class="bi bi-x-lg"></i>
        </button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive } from 'vue'

const emit = defineEmits(['filter'])

const filters = reactive({
  searchTerm: '',
  dateFrom: '',
  dateTo: '',
  timeFrom: '',
  city: ''
})

function emitFilters() {
  const params = {}
  if (filters.searchTerm) params.searchTerm = filters.searchTerm
  if (filters.dateFrom) params.dateFrom = filters.dateFrom
  if (filters.dateTo) params.dateTo = filters.dateTo
  if (filters.city) params.city = filters.city
  emit('filter', params)
}

function clearFilters() {
  Object.keys(filters).forEach(k => filters[k] = '')
  emit('filter', {})
}
</script>
