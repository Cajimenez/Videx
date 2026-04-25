<template>
  <nav class="navbar navbar-expand-lg navbar-videx sticky-top">
    <div class="container">
      <RouterLink class="navbar-brand" to="/">
        <i class="bi bi-play-circle-fill me-2"></i>Videx
      </RouterLink>
      <button class="navbar-toggler border-0" type="button" data-bs-toggle="collapse" data-bs-target="#navMenu">
        <span class="navbar-toggler-icon"></span>
      </button>
      <div class="collapse navbar-collapse" id="navMenu">
        <ul class="navbar-nav me-auto">
          <li class="nav-item">
            <RouterLink class="nav-link" to="/businesses">{{ $t('nav.businesses') }}</RouterLink>
          </li>
          <li class="nav-item">
            <RouterLink class="nav-link" to="/videos">{{ $t('nav.browseVideos') }}</RouterLink>
          </li>
        </ul>
        <ul class="navbar-nav ms-auto align-items-center gap-2">
          <li class="nav-item">
            <button class="btn btn-sm btn-outline-light rounded-pill px-3" @click="toggleLocale">
              {{ locale === 'es' ? 'EN' : 'ES' }}
            </button>
          </li>
          <template v-if="auth.isLoggedIn">
            <li class="nav-item" v-if="auth.isBusinessOwner">
              <RouterLink class="nav-link" to="/dashboard">
                <i class="bi bi-grid-3x3-gap me-1"></i>{{ $t('nav.dashboard') }}
              </RouterLink>
            </li>
            <li class="nav-item dropdown">
              <a class="nav-link dropdown-toggle d-flex align-items-center gap-2" href="#" data-bs-toggle="dropdown">
                <div class="avatar-circle">{{ initials }}</div>
                {{ auth.user?.firstName }}
              </a>
              <ul class="dropdown-menu dropdown-menu-end">
                <li><span class="dropdown-item-text text-muted small">{{ auth.user?.email }}</span></li>
                <li><hr class="dropdown-divider"></li>
                <li><a class="dropdown-item" href="#" @click.prevent="handleLogout">
                  <i class="bi bi-box-arrow-right me-2"></i>{{ $t('nav.logout') }}
                </a></li>
              </ul>
            </li>
          </template>
          <template v-else>
            <li class="nav-item">
              <RouterLink class="nav-link" to="/login">{{ $t('nav.login') }}</RouterLink>
            </li>
            <li class="nav-item">
              <RouterLink class="btn btn-light fw-semibold px-4 py-2 rounded-pill" to="/register">
                {{ $t('nav.getStarted') }}
              </RouterLink>
            </li>
          </template>
        </ul>
      </div>
    </div>
  </nav>
</template>

<script setup>
import { computed } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'

const auth = useAuthStore()
const router = useRouter()
const { locale } = useI18n()

const initials = computed(() => {
  if (!auth.user) return ''
  return `${auth.user.firstName?.[0] || ''}${auth.user.lastName?.[0] || ''}`.toUpperCase()
})

function handleLogout() {
  auth.logout()
  router.push('/')
}

function toggleLocale() {
  locale.value = locale.value === 'es' ? 'en' : 'es'
  localStorage.setItem('videx-locale', locale.value)
}
</script>

<style scoped>
.avatar-circle {
  width: 32px; height: 32px;
  background: rgba(255,255,255,0.2);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 0.75rem;
  font-weight: 700;
  color: #fff;
}
.navbar-toggler-icon {
  filter: invert(1);
}
</style>
