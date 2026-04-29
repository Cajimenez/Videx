<template>
  <footer class="site-footer">
    <div class="container">
      <div class="footer-grid">
        <!-- Brand -->
        <div>
          <div class="footer-brand">
            <i class="bi bi-play-circle-fill"></i>VidexCr
          </div>
          <p class="footer-desc">{{ $t('footer.taglineShort') }}</p>
        </div>

        <!-- Platform -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.platform') }}</h6>
          <ul class="footer-links">
            <li><RouterLink to="/businesses">{{ $t('footer.businesses') }}</RouterLink></li>
            <li><RouterLink to="/videos">{{ $t('footer.browseVideos') }}</RouterLink></li>
            <li v-if="!auth.isLoggedIn"><RouterLink to="/register">{{ $t('footer.getStarted') }}</RouterLink></li>
          </ul>
        </div>

        <!-- Pricing -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.pricing') }}</h6>
          <p class="footer-price-desc">{{ $t('footer.pricingDesc') }}</p>
          <RouterLink v-if="!auth.isLoggedIn" class="btn btn-videx-primary btn-sm" to="/register">
            {{ $t('footer.startToday') }}
          </RouterLink>
        </div>

        <!-- Support -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.support') }}</h6>
          <ul class="footer-links">
            <li>
              <a href="mailto:support@videxcr.com">
                <i class="bi bi-envelope me-1"></i>support@videxcr.com
              </a>
            </li>
          </ul>
          <p class="footer-price-desc mt-2">{{ $t('footer.supportDesc') }}</p>
        </div>
      </div>

      <div class="footer-bottom">
        <span>&copy; {{ year }} VidexCr. {{ $t('footer.rights') }}</span>
        <div class="footer-socials">
          <a href="#"><i class="bi bi-twitter-x"></i></a>
          <a href="#"><i class="bi bi-linkedin"></i></a>
          <a href="#"><i class="bi bi-github"></i></a>
        </div>
      </div>
    </div>
  </footer>
</template>

<script setup>
import { useAuthStore } from '@/stores/auth'
const auth = useAuthStore()
const year = new Date().getFullYear()
</script>

<style scoped>
.site-footer {
  background: var(--bg2);
  border-top: 1px solid var(--border);
  padding: 4rem 0 2rem;
  color: var(--text);
}
.footer-grid {
  display: grid;
  grid-template-columns: 2fr 1fr 1fr 1fr;
  gap: 3rem;
  margin-bottom: 3rem;
}
.footer-brand {
  font-size: 1.3rem;
  font-weight: 900;
  letter-spacing: -.5px;
  color: #fff;
  margin-bottom: .75rem;
}
.footer-brand i { color: var(--gold); margin-right: 8px; }
.footer-desc {
  font-size: .82rem;
  color: var(--muted);
  line-height: 1.8;
  max-width: 260px;
}
.footer-heading {
  font-size: .72rem;
  font-weight: 700;
  letter-spacing: 2px;
  text-transform: uppercase;
  color: var(--muted);
  margin-bottom: 1rem;
}
.footer-links {
  list-style: none;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 8px;
}
.footer-links a {
  font-size: .82rem;
  color: var(--muted);
  text-decoration: none;
  transition: color .2s;
}
.footer-links a:hover { color: var(--gold); }
.footer-price-desc { font-size: .82rem; color: var(--muted); line-height: 1.7; margin-bottom: 1rem; }

.footer-bottom {
  border-top: 1px solid var(--border);
  padding-top: 1.5rem;
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: .78rem;
  color: var(--muted);
}
.footer-socials { display: flex; gap: 1rem; }
.footer-socials a {
  color: var(--muted);
  font-size: 1rem;
  text-decoration: none;
  transition: color .2s;
}
.footer-socials a:hover { color: var(--gold); }

@media (max-width: 768px) {
  .footer-grid { grid-template-columns: 1fr; gap: 2rem; }
}
</style>
