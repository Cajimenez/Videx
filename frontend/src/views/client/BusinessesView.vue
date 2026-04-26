<template>
  <div class="container py-5">
    <div class="text-center mb-5">
      <h2 class="fw-bold">{{ $t('business.exploreTitle') }}</h2>
      <p class="text-muted">{{ $t('business.exploreSubtitle') }}</p>
    </div>

    <div class="row justify-content-center mb-5">
      <div class="col-md-6">
        <div class="input-group input-group-lg shadow-sm">
          <span class="input-group-text bg-white border-end-0"><i class="bi bi-search text-muted"></i></span>
          <input type="text" class="form-control border-start-0 ps-0"
            :placeholder="$t('business.search')"
            v-model="search" @input="handleSearch" />
        </div>
      </div>
    </div>

    <div v-if="loading" class="text-center py-5">
      <div class="spinner-border text-primary"></div>
    </div>
    <div v-else-if="businesses.length === 0" class="text-center py-5">
      <i class="bi bi-shop display-4 text-muted"></i>
      <p class="mt-3 text-muted">{{ $t('business.noBusinesses') }}</p>
    </div>
    <div v-else class="row g-4">
      <div class="col-md-4 col-lg-3" v-for="biz in businesses" :key="biz.id">
        <RouterLink :to="`/businesses/${biz.id}`" class="text-decoration-none">
          <div class="videx-card p-4 h-100 text-center">
            <div class="biz-logo-circle mb-3 mx-auto">
              <img v-if="biz.logoUrl" :src="getMediaUrl(biz.logoUrl)" alt="logo"
                class="w-100 h-100 rounded-circle" style="object-fit:cover" />
              <i v-else class="bi bi-shop fs-2 text-primary"></i>
            </div>
            <h6 class="fw-bold mb-1 text-dark">{{ biz.name }}</h6>
            <span class="badge bg-primary bg-opacity-10 text-primary mb-2 rounded-pill small">{{ biz.category }}</span>
            <p class="text-muted small mb-3" style="display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden">
              {{ biz.description }}
            </p>
            <div class="d-flex justify-content-around small text-muted border-top pt-2">
              <span><i class="bi bi-geo-alt me-1"></i>{{ biz.locationCount }}</span>
              <span><i class="bi bi-camera-video me-1"></i>{{ biz.videoCount }}</span>
            </div>
          </div>
        </RouterLink>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useBusinessStore } from '@/stores/business'
import { storeToRefs } from 'pinia'
import { getMediaUrl } from '@/utils/media'

const bizStore = useBusinessStore()
const { businesses, loading } = storeToRefs(bizStore)
const search = ref('')
let searchTimer = null

onMounted(() => bizStore.fetchAll())

function handleSearch() {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(() => bizStore.fetchAll({ search: search.value }), 400)
}
</script>

<style scoped>
.biz-logo-circle {
  width: 72px; height: 72px;
  background: #f0ebff;
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  overflow: hidden;
}
</style>
