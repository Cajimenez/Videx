<template>
  <div class="container py-5">
    <div class="text-center mb-5">
      <div class="section-eyebrow">{{ $t('business.exploreTitle') }}</div>
      <h2 class="section-title">{{ $t('business.exploreSubtitle') }}</h2>
    </div>

    <div class="row justify-content-center mb-5">
      <div class="col-md-6">
        <div class="input-group input-group-lg">
          <span class="input-group-text"><i class="bi bi-search"></i></span>
          <input type="text" class="form-control"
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
        <RouterLink :to="{ name: 'videos', query: { businessId: biz.id } }" class="text-decoration-none">
          <div class="videx-card p-4 h-100 text-center">
            <div class="biz-logo-circle mb-3 mx-auto">
              <img v-if="biz.logoUrl" :src="getMediaUrl(biz.logoUrl)" alt="logo"
                class="w-100 h-100 rounded-circle" style="object-fit:cover" />
              <i v-else class="bi bi-shop fs-2" style="color:var(--gold);"></i>
            </div>
            <h6 class="fw-bold mb-1" style="color:#fff;">{{ biz.name }}</h6>
            <span class="badge bg-primary bg-opacity-10 mb-2 rounded-pill small">{{ biz.category }}</span>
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
.section-eyebrow { font-size:.72rem; font-weight:700; letter-spacing:3px; text-transform:uppercase; color:var(--gold); margin-bottom:.75rem; }
.section-title { font-size:clamp(1.6rem,3vw,2.2rem); font-weight:800; letter-spacing:-1px; color:#fff; margin-bottom:.5rem; }

.biz-logo-circle {
  width: 72px; height: 72px;
  background: rgba(240,165,0,.1);
  border: 1px solid rgba(240,165,0,.2);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  overflow: hidden;
}
</style>
