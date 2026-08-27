<template>
  <nav class="navbar navbar-expand-lg navbar-videx sticky-top" :style="navbarStyle">
    <div class="container-fluid px-3 px-lg-4">
      <RouterLink class="navbar-brand" to="/">
        <i class="bi bi-play-circle-fill me-2" :style="{ color: accent.color }"></i>VidexCr
      </RouterLink>
      <button class="navbar-toggler border-0" type="button" @click="menuOpen = !menuOpen">
        <span class="navbar-toggler-icon"></span>
      </button>
      <div class="navbar-collapse collapse" :class="{ show: menuOpen }" id="navMenu">
        <ul class="navbar-nav me-auto">
          <li class="nav-item">
            <RouterLink class="nav-link" to="/businesses" @click="menuOpen = false">{{ $t('nav.businesses') }}</RouterLink>
          </li>
          <li class="nav-item">
            <RouterLink class="nav-link" to="/videos" @click="menuOpen = false">{{ $t('nav.browseVideos') }}</RouterLink>
          </li>
        </ul>

        <ul class="navbar-nav ms-auto align-items-center gap-2">
          <!-- Language toggle -->
          <li class="nav-item">
            <button
              class="btn btn-sm rounded-pill px-3 lang-btn"
              :style="{ borderColor: accent.color, color: accent.color }"
              @click="toggleLocale"
            >
              {{ locale === 'es' ? 'EN' : 'ES' }}
            </button>
          </li>

          <template v-if="auth.isLoggedIn">
            <!-- Dashboard link (business owners) -->
            <li class="nav-item" v-if="auth.isBusinessOwner">
              <RouterLink class="nav-link" to="/dashboard" @click="menuOpen = false">
                <i class="bi bi-grid-3x3-gap me-1"></i>{{ $t('nav.dashboard') }}
              </RouterLink>
            </li>

            <!-- User dropdown — pure Vue, no Bootstrap JS dependency -->
            <li class="nav-item position-relative" ref="dropdownRef">
              <button
                class="btn nav-link d-flex align-items-center gap-2 py-1 px-2 user-toggle"
                @click.stop="toggleDropdown"
                type="button"
              >
                <div class="nav-avatar" :style="{ borderColor: accent.color }">
                  <img v-if="avatarUrl" :src="avatarUrl" :alt="auth.user?.firstName" class="nav-avatar-img" />
                  <span v-else class="nav-avatar-initials">{{ initials }}</span>
                </div>
                <span class="d-none d-lg-inline text-white">{{ auth.user?.firstName }}</span>
                <i class="bi bi-chevron-down text-white chevron" :class="{ rotated: open }" style="font-size:.7rem;"></i>
              </button>

              <!-- Dropdown panel -->
              <div v-show="open" class="user-dropdown-menu shadow-lg">
                <!-- User info header -->
                <div class="px-3 py-3 d-flex align-items-center gap-3 border-bottom">
                  <div class="dropdown-avatar">
                    <img v-if="avatarUrl" :src="avatarUrl" :alt="auth.user?.firstName" class="dropdown-avatar-img" />
                    <span v-else class="dropdown-avatar-initials">{{ initials }}</span>
                  </div>
                  <div class="min-w-0">
                    <div class="fw-semibold small text-dark text-truncate">
                      {{ auth.user?.firstName }} {{ auth.user?.lastName }}
                    </div>
                    <div class="text-muted text-truncate" style="font-size:.72rem;">
                      {{ auth.user?.email }}
                    </div>
                  </div>
                </div>

                <!-- My Profile -->
                <RouterLink v-if="auth.isBusinessOwner"
                  class="user-dropdown-item"
                  to="/dashboard/user-profile"
                  @click="open = false">
                  <i class="bi bi-person-circle text-primary"></i>
                  {{ $t('nav.myProfile') }}
                </RouterLink>

                <!-- Dashboard -->
                <RouterLink v-if="auth.isBusinessOwner"
                  class="user-dropdown-item"
                  to="/dashboard"
                  @click="open = false">
                  <i class="bi bi-grid-3x3-gap text-secondary"></i>
                  {{ $t('nav.dashboard') }}
                </RouterLink>

                <div v-if="auth.isBusinessOwner" class="border-top mx-2 my-1"></div>

                <!-- Logout -->
                <button class="user-dropdown-item text-danger w-100 border-0 bg-transparent text-start"
                  @click="handleLogout">
                  <i class="bi bi-box-arrow-right"></i>
                  {{ $t('nav.logout') }}
                </button>
              </div>
            </li>
          </template>

          <template v-else>
            <li class="nav-item">
              <RouterLink class="nav-link" to="/login" @click="menuOpen = false">{{ $t('nav.login') }}</RouterLink>
            </li>
            <li class="nav-item">
              <RouterLink
                class="btn fw-semibold px-4 py-2 cta-btn"
                :style="ctaStyle"
                to="/register"
                @click="menuOpen = false"
              >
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
import { ref, computed, onMounted, onBeforeUnmount, watch } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useProductStore } from '@/stores/product'
import { useRouter, useRoute } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { getMediaUrl } from '@/utils/media'

const auth = useAuthStore()
const productStore = useProductStore()
const router = useRouter()
const route = useRoute()
const { locale } = useI18n()

const open     = ref(false)
const menuOpen = ref(false)
const dropdownRef = ref(null)

const ACCENTS = {
  sports:      { color: '#00e676', rgb: '0,230,118',   text: '#000' },
  empresas:    { color: '#3b82f6', rgb: '59,130,246',  text: '#fff' },
  experiences: { color: '#f5a623', rgb: '245,166,35',  text: '#000' },
  default:     { color: '#f0a500', rgb: '240,165,0',   text: '#000' },
}

const accent = computed(() =>
  ACCENTS[route.name] ?? ACCENTS[productStore.active] ?? ACCENTS.default
)

const navbarStyle = computed(() => ({
  borderBottom: `1px solid rgba(${accent.value.rgb},.25)`,
}))

const ctaStyle = computed(() => ({
  background: accent.value.color,
  color: accent.value.text,
  border: 'none',
}))

const initials = computed(() => {
  if (!auth.user) return ''
  return `${auth.user.firstName?.[0] || ''}${auth.user.lastName?.[0] || ''}`.toUpperCase()
})

const avatarUrl = computed(() => {
  const url = auth.user?.profilePictureUrl
  return url ? getMediaUrl(url) : null
})

function toggleDropdown() {
  open.value = !open.value
}

// Close when clicking anywhere outside the dropdown
function onClickOutside(e) {
  if (dropdownRef.value && !dropdownRef.value.contains(e.target)) {
    open.value = false
  }
}

// Close on route change (navigation via RouterLink or programmatic)
watch(route, () => { open.value = false; menuOpen.value = false })

onMounted(() => document.addEventListener('click', onClickOutside))
onBeforeUnmount(() => document.removeEventListener('click', onClickOutside))

function handleLogout() {
  open.value = false
  auth.logout()
  router.push('/')
}

function toggleLocale() {
  locale.value = locale.value === 'es' ? 'en' : 'es'
  localStorage.setItem('videx-locale', locale.value)
}
</script>

<style scoped>
/* Toggle button */
.user-toggle {
  background: transparent;
  border: none;
  outline: none;
  cursor: pointer;
}
.user-toggle:focus { box-shadow: none; }

.chevron { transition: transform .2s ease; }
.chevron.rotated { transform: rotate(180deg); }

/* Small avatar in the navbar */
.nav-avatar {
  width: 34px; height: 34px;
  border-radius: 50%;
  overflow: hidden;
  flex-shrink: 0;
  background: rgba(255,255,255,.2);
  border: 2px solid rgba(255,255,255,.35);
  display: flex; align-items: center; justify-content: center;
}
.nav-avatar-img  { width: 100%; height: 100%; object-fit: cover; }
.nav-avatar-initials { font-size: .72rem; font-weight: 700; color: #fff; line-height: 1; }

/* Dropdown panel */
.user-dropdown-menu {
  position: absolute;
  top: calc(100% + 6px);
  right: 0;
  min-width: 230px;
  background: #fff;
  border-radius: 12px;
  overflow: hidden;
  z-index: 9999;
  border: 1px solid rgba(0,0,0,.08);
}

/* Avatar inside dropdown header */
.dropdown-avatar {
  width: 42px; height: 42px;
  border-radius: 50%;
  overflow: hidden;
  flex-shrink: 0;
  background: var(--videx-gradient);
  display: flex; align-items: center; justify-content: center;
}
.dropdown-avatar-img    { width: 100%; height: 100%; object-fit: cover; }
.dropdown-avatar-initials { font-size: .85rem; font-weight: 700; color: #fff; }

/* Menu items */
.user-dropdown-item {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px 16px;
  font-size: .875rem;
  color: #1a1a2e;
  text-decoration: none;
  cursor: pointer;
  transition: background .12s;
}
.user-dropdown-item:hover { background: #f3f0ff; }
.user-dropdown-item.text-danger { color: #dc3545 !important; }
.user-dropdown-item.text-danger:hover { background: #fff0f0; }

.navbar-toggler-icon { filter: invert(1); }

.lang-btn {
  border-width: 1px;
  border-style: solid;
  background: transparent;
  font-size: .8rem;
  font-weight: 600;
  transition: opacity .2s;
}
.lang-btn:hover { opacity: .75; }

.cta-btn {
  border-radius: 999px;
  transition: opacity .2s, transform .15s;
  font-size: .9rem;
}
.cta-btn:hover { opacity: .88; transform: translateY(-1px); }
</style>
