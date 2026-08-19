import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

// Public views
import HomeView from '@/views/HomeView.vue'
import SportsView from '@/views/SportsView.vue'
import EmpresasView from '@/views/EmpresasView.vue'
import ExperiencesView from '@/views/ExperiencesView.vue'
import LoginView from '@/views/auth/LoginView.vue'
import RegisterView from '@/views/auth/RegisterView.vue'
import BusinessesView from '@/views/client/BusinessesView.vue'
import BusinessDetailView from '@/views/client/BusinessDetailView.vue'
import VideoBrowseView from '@/views/client/VideoBrowseView.vue'
import VideoWatchView from '@/views/client/VideoWatchView.vue'
import PayPalReturnView from '@/views/payment/PayPalReturnView.vue'

// Owner dashboard
import DashboardLayout from '@/views/owner/DashboardLayout.vue'
import DashboardOverview from '@/views/owner/DashboardOverview.vue'
import BusinessProfileView from '@/views/owner/BusinessProfileView.vue'
import LocationsView from '@/views/owner/LocationsView.vue'
import VideosView from '@/views/owner/VideosView.vue'
import SubscriptionView from '@/views/owner/SubscriptionView.vue'
import UserProfileView from '@/views/owner/UserProfileView.vue'
import NotFoundView from '@/views/NotFoundView.vue'

const routes = [
  // Public (redirects to /videos when already logged in)
  { path: '/', name: 'home', component: HomeView, meta: { guestOnly: true } },
  { path: '/sports', name: 'sports', component: SportsView, meta: { guestOnly: true } },
  { path: '/empresas', name: 'empresas', component: EmpresasView, meta: { guestOnly: true } },
  { path: '/experiences', name: 'experiences', component: ExperiencesView, meta: { guestOnly: true } },
  { path: '/login', name: 'login', component: LoginView, meta: { guestOnly: true } },
  { path: '/register', name: 'register', component: RegisterView, meta: { guestOnly: true } },
  { path: '/businesses', name: 'businesses', component: BusinessesView },
  { path: '/businesses/:id', name: 'business-detail', component: BusinessDetailView },
  { path: '/videos', name: 'videos', component: VideoBrowseView },
  { path: '/videos/:id/watch', name: 'video-watch', component: VideoWatchView },
  { path: '/payment/paypal/return', name: 'paypal-return', component: PayPalReturnView },
  { path: '/forgot-password', redirect: { name: 'login', query: { forgot: '1' } } },

  // Business Owner (protected, nested layout)
  {
    path: '/dashboard',
    component: DashboardLayout,
    meta: { requiresAuth: true, role: 'BusinessOwner' },
    children: [
      { path: '', name: 'dashboard', component: DashboardOverview },
      { path: 'profile', name: 'business-profile', component: BusinessProfileView },
      { path: 'locations', name: 'locations', component: LocationsView },
      { path: 'videos', name: 'owner-videos', component: VideosView },
      { path: 'subscription', name: 'subscription', component: SubscriptionView },
      { path: 'user-profile', name: 'user-profile', component: UserProfileView }
    ]
  },

  // 404 catch-all
  { path: '/:pathMatch(.*)*', name: 'not-found', component: NotFoundView }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 })
})

router.beforeEach((to, from, next) => {
  const auth = useAuthStore()

  // Redirect logged-in users away from guest-only pages (home, login, register)
  if (to.meta.guestOnly && auth.isLoggedIn) {
    next({ name: auth.isBusinessOwner ? 'dashboard' : 'videos' })
    return
  }

  // Protect auth-required routes
  if (to.meta.requiresAuth && !auth.isLoggedIn) {
    next({ name: 'login', query: { redirect: to.fullPath } })
    return
  }

  // Protect role-specific routes
  if (to.meta.role && auth.user?.role !== to.meta.role) {
    next({ name: 'videos' })
    return
  }

  next()
})

export default router
