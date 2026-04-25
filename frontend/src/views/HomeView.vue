<template>
  <!-- Hero -->
  <section class="hero-section">
    <div class="container">
      <div class="row align-items-center">
        <div class="col-lg-6">
          <h1 class="mb-4">
            {{ $t('home.hero.monitorTitle') }}<br>
            <span class="text-warning">{{ $t('home.hero.fromAnywhere') }}</span>
          </h1>
          <p class="lead mb-5 opacity-90">
            {{ $t('home.hero.heroSubtitle') }}
          </p>
          <div class="d-flex gap-3 flex-wrap">
            <RouterLink to="/register" class="btn btn-warning btn-lg fw-bold px-5 rounded-pill">
              {{ $t('home.hero.startTrial') }}
            </RouterLink>
            <RouterLink to="/videos" class="btn btn-outline-light btn-lg px-5 rounded-pill">
              {{ $t('home.hero.browseVideos') }}
            </RouterLink>
          </div>
        </div>
        <div class="col-lg-6 text-center mt-5 mt-lg-0">
          <i class="bi bi-camera-video" style="font-size: 9rem; opacity: 0.25;"></i>
        </div>
      </div>
    </div>
  </section>

  <!-- Features -->
  <section class="py-5">
    <div class="container">
      <h2 class="text-center fw-bold mb-2">{{ $t('home.features.title') }}</h2>
      <p class="text-center text-muted mb-5">{{ $t('home.features.subtitle') }}</p>
      <div class="row g-4">
        <div class="col-md-4" v-for="feat in features" :key="feat.titleKey">
          <div class="videx-card p-4 h-100">
            <div class="rounded-3 mb-3 p-3 d-inline-block" :style="{ background: feat.bg }">
              <i :class="feat.icon" class="fs-3" :style="{ color: feat.color }"></i>
            </div>
            <h5 class="fw-bold">{{ $t(feat.titleKey) }}</h5>
            <p class="text-muted small mb-0">{{ $t(feat.descKey) }}</p>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Pricing -->
  <section class="py-5 bg-light">
    <div class="container text-center">
      <h2 class="fw-bold mb-2">{{ $t('home.pricing.title') }}</h2>
      <p class="text-muted mb-5">{{ $t('home.pricing.subtitle') }}</p>
      <div class="row justify-content-center">
        <div class="col-md-5">
          <div class="videx-card p-5">
            <span class="badge rounded-pill mb-3 px-3 py-2" style="background: var(--videx-gradient); font-size: 0.85rem;">{{ $t('home.pricing.mostPopular') }}</span>
            <h3 class="fw-bold display-4">$40<small class="fs-5 text-muted">/mo</small></h3>
            <p class="text-muted mb-4">{{ $t('home.pricing.everythingForBusiness') }}</p>
            <ul class="list-unstyled text-start mb-4">
              <li class="py-1" v-for="fKey in planFeatureKeys" :key="fKey">
                <i class="bi bi-check-circle-fill text-success me-2"></i>{{ $t(fKey) }}
              </li>
            </ul>
            <RouterLink to="/register" class="btn btn-videx-primary w-100 py-3">
              {{ $t('home.pricing.getStartedToday') }}
            </RouterLink>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Stats -->
  <section class="py-5" style="background: var(--videx-gradient);">
    <div class="container text-white text-center">
      <div class="row g-4">
        <div class="col-6 col-md-3" v-for="s in stats" :key="s.value">
          <div class="fs-2 fw-bold">{{ s.value }}</div>
          <div class="opacity-75 small">{{ $t(s.labelKey) }}</div>
        </div>
      </div>
    </div>
  </section>
</template>

<script setup>
const features = [
  { titleKey: 'home.features.multiLocationMgmt', descKey: 'home.features.multiLocationMgmtDesc', icon: 'bi bi-geo-alt-fill', bg: 'rgba(108,61,224,0.1)', color: 'var(--videx-primary)' },
  { titleKey: 'home.features.smartVideoFilter', descKey: 'home.features.smartVideoFilterDesc', icon: 'bi bi-funnel-fill', bg: 'rgba(245,166,35,0.1)', color: 'var(--videx-secondary)' },
  { titleKey: 'home.features.secureScalable', descKey: 'home.features.secureScalableDesc', icon: 'bi bi-shield-check', bg: 'rgba(40,199,111,0.1)', color: '#28c76f' }
]
const planFeatureKeys = [
  'home.planFeatures.unlimitedUploads',
  'home.planFeatures.multipleLocations',
  'home.planFeatures.advancedFiltering',
  'home.planFeatures.businessDashboard',
  'home.planFeatures.clientAccess',
  'home.planFeatures.prioritySupport',
]
const stats = [
  { value: '500+', labelKey: 'home.stats.businesses500' },
  { value: '10K+', labelKey: 'home.stats.videos10k' },
  { value: '50K+', labelKey: 'home.stats.views50k' },
  { value: '99.9%', labelKey: 'home.stats.uptime' }
]
</script>
