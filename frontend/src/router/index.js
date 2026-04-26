import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

// Public views
import HomeView from '@/views/HomeView.vue'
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

const routes = [
  // Public
  { path: '/', name: 'home', component: HomeView },
  { path: '/login', name: 'login', component: LoginView },
  { path: '/register', name: 'register', component: RegisterView },
  { path: '/businesses', name: 'businesses', component: BusinessesView },
  { path: '/businesses/:id', name: 'business-detail', component: BusinessDetailView },
  { path: '/videos', name: 'videos', component: VideoBrowseView },
  { path: '/videos/:id/watch', name: 'video-watch', component: VideoWatchView },
  { path: '/payment/paypal/return', name: 'paypal-return', component: PayPalReturnView },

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
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 })
})

router.beforeEach((to, from, next) => {
  const auth = useAuthStore()
  if (to.meta.requiresAuth && !auth.isLoggedIn) {
    next({ name: 'login', query: { redirect: to.fullPath } })
  } else if (to.meta.role && auth.user?.role !== to.meta.role) {
    next({ name: 'home' })
  } else {
    next()
  }
})

export default router
