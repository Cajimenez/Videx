<template>
  <div class="d-flex" style="min-height: calc(100vh - 70px);">
    <!-- Sidebar -->
    <nav class="dashboard-sidebar d-none d-md-flex flex-column flex-shrink-0">
      <div class="px-2 mt-2 flex-grow-1">
        <div class="text-muted fw-semibold text-uppercase px-2 mb-2"
          style="font-size:0.68rem;letter-spacing:.1em;">
          {{ $t('dashboard.menu') }}
        </div>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'dashboard' }" to="/dashboard">
          <i class="bi bi-speedometer2"></i>{{ $t('dashboard.overview') }}
        </RouterLink>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'business-profile' }"
          to="/dashboard/profile">
          <i class="bi bi-shop"></i>{{ $t('dashboard.businessProfile') }}
        </RouterLink>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'locations' }"
          to="/dashboard/locations">
          <i class="bi bi-geo-alt"></i>{{ $t('dashboard.locations') }}
        </RouterLink>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'owner-videos' }"
          to="/dashboard/videos">
          <i class="bi bi-camera-video"></i>{{ $t('dashboard.videos') }}
        </RouterLink>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'subscription' }"
          to="/dashboard/subscription">
          <i class="bi bi-credit-card"></i>{{ $t('dashboard.subscription') }}
        </RouterLink>
        <RouterLink class="sidebar-link" :class="{ active: $route.name === 'user-profile' }"
          to="/dashboard/user-profile">
          <i class="bi bi-person-circle"></i>{{ $t('dashboard.userProfile') }}
        </RouterLink>
      </div>

      <!-- Logout button at the bottom -->
      <div class="px-2 pb-3">
        <hr class="my-2" />
        <button class="sidebar-link w-100 border-0 sidebar-logout bg-transparent" @click="handleLogout">
          <i class="bi bi-box-arrow-right"></i>{{ $t('nav.logout') }}
        </button>
      </div>
    </nav>

    <!-- Content area -->
    <div class="flex-grow-1 p-4 overflow-auto">
      <RouterView />
    </div>
  </div>
</template>

<script setup>
import { onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useBusinessStore } from '@/stores/business'
import { useProductStore } from '@/stores/product'
import { useRouter } from 'vue-router'
import { storeToRefs } from 'pinia'

const auth = useAuthStore()
const router = useRouter()
const bizStore = useBusinessStore()
const productStore = useProductStore()
const { myBusiness } = storeToRefs(bizStore)

const SPORTS_CATEGORIES = new Set([
  'Padel Court', 'Soccer 5 Field', 'Soccer 7 Field', 'Full Soccer Field',
  'Basketball Court', 'Tennis Court', 'Volleyball Court', 'Baseball Field',
  'Swimming Pool', 'Gym / CrossFit', 'Martial Arts / Boxing',
  'Bowling Alley', 'Sports Complex',
])

const EXPERIENCES_CATEGORIES = new Set([
  'Hotel', 'Bar / Nightclub', 'Other',
])

function categoryToProduct(category) {
  if (!category) return 'empresas'
  if (SPORTS_CATEGORIES.has(category)) return 'sports'
  if (EXPERIENCES_CATEGORIES.has(category)) return 'experiences'
  return 'empresas'
}

onMounted(async () => {
  if (!myBusiness.value) await bizStore.fetchMy()
  if (myBusiness.value?.category) {
    productStore.setProduct(categoryToProduct(myBusiness.value.category))
  }
})

function handleLogout() {
  auth.logout()
  router.push('/')
}
</script>

<style scoped>
.sidebar-logout {
  color: #f87171 !important;
}
.sidebar-logout:hover {
  background: rgba(220,53,69,.08) !important;
  color: #ff6b6b !important;
}
</style>
