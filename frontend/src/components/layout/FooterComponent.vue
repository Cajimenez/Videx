<template>
  <footer class="footer mt-auto py-4 bg-dark text-light">
    <div class="container">
      <div class="row">
        <div class="col-md-4 mb-3">
          <div class="fw-bold fs-5 mb-2">
            <i class="bi bi-play-circle-fill me-1 text-primary"></i>Videx
          </div>
          <p class="text-muted small">{{ $t('footer.taglineShort') }}</p>
        </div>
        <div class="col-md-4 mb-3">
          <h6 class="fw-semibold mb-3">{{ $t('footer.platform') }}</h6>
          <ul class="list-unstyled">
            <li><RouterLink class="text-muted text-decoration-none small" to="/businesses">{{ $t('footer.businesses') }}</RouterLink></li>
            <li><RouterLink class="text-muted text-decoration-none small" to="/videos">{{ $t('footer.browseVideos') }}</RouterLink></li>
            <li v-if="!auth.isLoggedIn"><RouterLink class="text-muted text-decoration-none small" to="/register">{{ $t('footer.getStarted') }}</RouterLink></li>
          </ul>
        </div>
        <div class="col-md-4 mb-3">
          <h6 class="fw-semibold mb-3">{{ $t('footer.pricing') }}</h6>
          <p class="text-muted small">{{ $t('footer.pricingDesc') }}</p>
          <RouterLink v-if="!auth.isLoggedIn" class="btn btn-sm btn-outline-light" to="/register">{{ $t('footer.startToday') }}</RouterLink>
        </div>
      </div>
      <hr class="border-secondary">
      <p class="text-white-50 small text-center mb-0">&copy; {{ year }} VidexCr. {{ $t('footer.rights') }}</p>
    </div>
  </footer>
</template>

<script setup>
import { useAuthStore } from '@/stores/auth'
const auth = useAuthStore()
const year = new Date().getFullYear()
</script>
