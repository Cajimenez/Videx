<template>
  <footer class="site-footer" :style="footerStyle">
    <div class="container">
      <div class="footer-grid">
        <!-- Brand -->
        <div>
          <div class="footer-brand">
            <i class="bi bi-play-circle-fill" :style="{ color: accent.color }"></i>VidexCr
          </div>
          <p class="footer-desc">{{ $t('footer.taglineShort') }}</p>

          <!-- Product badge on product pages -->
          <span v-if="productLabel" class="footer-product-badge" :style="badgeStyle">
            {{ productLabel }}
          </span>
        </div>

        <!-- Platform -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.platform') }}</h6>
          <ul class="footer-links">
            <li><RouterLink to="/businesses" :style="linkHoverVars">{{ $t('footer.businesses') }}</RouterLink></li>
            <li><RouterLink to="/videos" :style="linkHoverVars">{{ $t('footer.browseVideos') }}</RouterLink></li>
            <li v-if="!auth.isLoggedIn"><RouterLink to="/register" :style="linkHoverVars">{{ $t('footer.getStarted') }}</RouterLink></li>
          </ul>
        </div>

        <!-- Pricing -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.pricing') }}</h6>
          <p class="footer-price-desc">{{ $t('footer.pricingDesc') }}</p>
          <RouterLink
            v-if="!auth.isLoggedIn"
            class="btn btn-sm footer-cta"
            :style="ctaStyle"
            to="/register"
          >
            {{ $t('footer.startToday') }}
          </RouterLink>
        </div>

        <!-- Support -->
        <div>
          <h6 class="footer-heading">{{ $t('footer.support') }}</h6>
          <ul class="footer-links">
            <li>
              <a href="mailto:support@videxcr.com" :style="linkHoverVars">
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
          <a href="#" :style="linkHoverVars"><i class="bi bi-twitter-x"></i></a>
          <a href="#" :style="linkHoverVars"><i class="bi bi-linkedin"></i></a>
          <a href="#" :style="linkHoverVars"><i class="bi bi-github"></i></a>
        </div>
      </div>
    </div>
  </footer>
</template>

<script setup>
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useProductStore } from '@/stores/product'
import { useI18n } from 'vue-i18n'

const auth = useAuthStore()
const productStore = useProductStore()
const route = useRoute()
const { t } = useI18n()
const year = new Date().getFullYear()

const ACCENTS = {
  sports:      { color: '#00e676', rgb: '0,230,118',  text: '#000' },
  empresas:    { color: '#3b82f6', rgb: '59,130,246', text: '#fff' },
  experiences: { color: '#f5a623', rgb: '245,166,35', text: '#000' },
  default:     { color: '#f0a500', rgb: '240,165,0',  text: '#000' },
}

const PRODUCT_LABELS = {
  sports:      'Videx Sports',
  empresas:    'Videx Empresas',
  experiences: 'Videx Experiences',
}

const activeProduct = computed(() => ACCENTS[route.name] ? route.name : productStore.active)
const accent = computed(() => ACCENTS[activeProduct.value] ?? ACCENTS.default)
const productLabel = computed(() => PRODUCT_LABELS[activeProduct.value] ?? null)

const footerStyle = computed(() => ({
  borderTop: `1px solid rgba(${accent.value.rgb},.3)`,
}))

const ctaStyle = computed(() => ({
  background: accent.value.color,
  color: accent.value.text,
  border: 'none',
  borderRadius: '999px',
  fontWeight: 600,
}))

const badgeStyle = computed(() => ({
  background: `rgba(${accent.value.rgb},.12)`,
  color: accent.value.color,
  border: `1px solid rgba(${accent.value.rgb},.3)`,
}))

// CSS custom property so links can use it in :hover via JS-injected var
const linkHoverVars = computed(() => ({
  '--link-accent': accent.value.color,
}))
</script>

<style scoped>
.site-footer {
  background: var(--bg2);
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
.footer-brand i { margin-right: 8px; }
.footer-desc {
  font-size: .82rem;
  color: var(--muted);
  line-height: 1.8;
  max-width: 260px;
}
.footer-product-badge {
  display: inline-block;
  font-size: .7rem;
  font-weight: 700;
  letter-spacing: 1px;
  text-transform: uppercase;
  padding: 3px 10px;
  border-radius: 999px;
  margin-top: .5rem;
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
.footer-links a:hover { color: var(--link-accent, var(--gold)); }
.footer-price-desc { font-size: .82rem; color: var(--muted); line-height: 1.7; margin-bottom: 1rem; }

.footer-cta { transition: opacity .2s, transform .15s; }
.footer-cta:hover { opacity: .85; transform: translateY(-1px); }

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
.footer-socials a:hover { color: var(--link-accent, var(--gold)); }

@media (max-width: 768px) {
  .footer-grid { grid-template-columns: 1fr; gap: 2rem; }
}
</style>
