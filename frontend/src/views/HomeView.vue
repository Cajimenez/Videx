<template>
  <!-- Hero -->
  <section class="hero-section">
    <div class="container position-relative" style="z-index:1;">
      <div class="row align-items-center">
        <div class="col-lg-6">
          <div class="hero-badge mb-4">
            <span class="badge-dot"></span>
            {{ $t('home.hero.monitorTitle') }}
          </div>
          <h1 class="mb-4">
            {{ $t('home.hero.monitorTitle') }}<br>
            <em class="hero-em">{{ $t('home.hero.fromAnywhere') }}</em>
          </h1>
          <p class="hero-sub mb-5">{{ $t('home.hero.heroSubtitle') }}</p>
          <div class="d-flex gap-3 flex-wrap">
            <RouterLink to="/register" class="btn btn-videx-primary btn-lg px-5 fw-bold">
              {{ $t('home.hero.startTrial') }} →
            </RouterLink>
            <RouterLink to="/videos" class="btn btn-ghost-hero btn-lg px-5">
              <i class="bi bi-play-circle me-2"></i>{{ $t('home.hero.browseVideos') }}
            </RouterLink>
          </div>
        </div>
        <div class="col-lg-6 text-center mt-5 mt-lg-0">
          <div class="hero-visual-card">
            <div class="hvc-header">
              <span class="hvc-dot r"></span><span class="hvc-dot y"></span><span class="hvc-dot g"></span>
              <span class="hvc-title">Live Dashboard</span>
              <span class="hvc-live">● LIVE</span>
            </div>
            <div class="hvc-stats">
              <div class="hvc-stat"><div class="hvc-num">24</div><div class="hvc-lbl">Videos today</div></div>
              <div class="hvc-stat"><div class="hvc-num">3</div><div class="hvc-lbl">Locations</div></div>
              <div class="hvc-stat"><div class="hvc-num">1.2K</div><div class="hvc-lbl">Views / wk</div></div>
            </div>
            <div class="hvc-video">
              <i class="bi bi-camera-video hvc-icon"></i>
              <div class="hvc-glow"></div>
              <span class="hvc-tag">Main Entrance</span>
              <span class="hvc-dur">02:34</span>
            </div>
            <div class="hvc-bars">
              <div v-for="(h,i) in barHeights" :key="i" class="hvc-bar" :style="{height: h+'%'}" :class="{hi: i===8||i===3}"></div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Stats -->
  <div class="stats-band">
    <div class="container">
      <div class="row g-0">
        <div class="col-6 col-md-3" v-for="s in stats" :key="s.value">
          <div class="stat-band-item">
            <div class="sbi-num">{{ s.value }}</div>
            <div class="sbi-lbl">{{ $t(s.labelKey) }}</div>
          </div>
        </div>
      </div>
    </div>
  </div>

  <!-- Features -->
  <section class="py-6">
    <div class="container">
      <div class="text-center mb-5">
        <div class="section-eyebrow">Platform capabilities</div>
        <h2 class="section-title">{{ $t('home.features.title') }}</h2>
        <p class="section-sub">{{ $t('home.features.subtitle') }}</p>
      </div>
      <div class="row g-4">
        <div class="col-md-4" v-for="feat in features" :key="feat.titleKey">
          <div class="feat-card h-100">
            <div class="feat-icon-wrap" :style="{ background: feat.bg }">
              <i :class="feat.icon" :style="{ color: feat.color }"></i>
            </div>
            <h5 class="feat-title">{{ $t(feat.titleKey) }}</h5>
            <p class="feat-desc">{{ $t(feat.descKey) }}</p>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Partners -->
  <section class="py-6 partners-section">
    <div class="container text-center">
      <div class="section-eyebrow">{{ $t('home.partners.eyebrow') }}</div>
      <h2 class="section-title">{{ $t('home.partners.title') }}</h2>
      <p class="section-sub mb-5">{{ $t('home.partners.subtitle') }}</p>
      <div class="partners-grid">
        <!-- OC Solutions -->
        <div class="partner-card">
          <div class="partner-logo-wrap">
            <img :src="ocSolutionsLogo" alt="OC Solutions Technology" class="partner-logo" />
          </div>
          <div class="partner-info">
            <h5 class="partner-name">OC Solutions</h5>
            <p class="partner-tagline">Technology</p>
          </div>
          <div class="partner-socials">
            <a href="https://www.instagram.com/oc.solutions.cr?igsh=MW9qMDUxN20xbjNhaQ==" target="_blank" rel="noopener noreferrer" class="partner-social-btn" title="Instagram">
              <i class="bi bi-instagram"></i>
            </a>
            <a href="https://www.facebook.com/share/1CoWs5zm75/?mibextid=wwXIfr" target="_blank" rel="noopener noreferrer" class="partner-social-btn" title="Facebook">
              <i class="bi bi-facebook"></i>
            </a>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Pricing -->
  <section class="py-6" style="background:var(--bg2); border-top:1px solid var(--border); border-bottom:1px solid var(--border);">
    <div class="container text-center">
      <div class="section-eyebrow">{{ $t('home.pricing.title') }}</div>
      <h2 class="section-title">{{ $t('home.pricing.subtitle') }}</h2>
      <p class="section-sub mb-5">{{ $t('home.pricing.noHiddenFees') }}</p>

      <div class="pricing-grid">

        <!-- Monthly -->
        <div class="plan-card">
          <div class="plan-label">{{ $t('home.pricing.monthly') }}</div>
          <div class="plan-price">
            <span class="plan-currency">₡</span><span class="plan-amount">64</span><span class="plan-per">{{ $t('home.pricing.perMonth') }}</span>
          </div>
          <p class="plan-desc">{{ $t('home.pricing.monthlyDesc') }}</p>
          <ul class="pricing-features mb-4">
            <li v-for="fKey in planFeatureKeys" :key="fKey">
              <i class="bi bi-check-lg check-icon"></i>{{ $t(fKey) }}
            </li>
          </ul>
          <RouterLink to="/register" class="btn btn-ghost-hero w-100 py-2 fw-bold">
            {{ $t('home.pricing.getStartedToday') }} →
          </RouterLink>
        </div>

        <!-- 6 months -->
        <div class="plan-card">
          <div class="plan-label">{{ $t('home.pricing.sixMonths') }}</div>
          <div class="plan-savings-badge">{{ $t('home.pricing.save1') }}</div>
          <div class="plan-price">
            <span class="plan-currency">₡</span><span class="plan-amount">63<span class="plan-cents">.36</span></span><span class="plan-per">{{ $t('home.pricing.perMonth') }}</span>
          </div>
          <p class="plan-total">{{ $t('home.pricing.totalBilled') }} <strong>₡380.16</strong></p>
          <p class="plan-normal">{{ $t('home.pricing.normalPrice') }} <s>₡384</s></p>
          <ul class="pricing-features mb-4">
            <li v-for="fKey in planFeatureKeys" :key="fKey">
              <i class="bi bi-check-lg check-icon"></i>{{ $t(fKey) }}
            </li>
          </ul>
          <RouterLink to="/register" class="btn btn-ghost-hero w-100 py-2 fw-bold">
            {{ $t('home.pricing.getStartedToday') }} →
          </RouterLink>
        </div>

        <!-- 12 months — most popular -->
        <div class="plan-card plan-card--featured">
          <div class="plan-badge">★ {{ $t('home.pricing.mostPopular') }}</div>
          <div class="plan-label">{{ $t('home.pricing.twelveMonths') }}</div>
          <div class="plan-savings-badge plan-savings-badge--purple">{{ $t('home.pricing.save2') }}</div>
          <div class="plan-price">
            <span class="plan-currency">₡</span><span class="plan-amount">62<span class="plan-cents">.72</span></span><span class="plan-per">{{ $t('home.pricing.perMonth') }}</span>
          </div>
          <p class="plan-total">{{ $t('home.pricing.totalBilled') }} <strong>₡752.64</strong></p>
          <p class="plan-normal">{{ $t('home.pricing.normalPrice') }} <s>₡768</s></p>
          <ul class="pricing-features mb-4">
            <li v-for="fKey in planFeatureKeys" :key="fKey">
              <i class="bi bi-check-lg check-icon"></i>{{ $t(fKey) }}
            </li>
          </ul>
          <RouterLink to="/register" class="btn btn-videx-primary w-100 py-2 fw-bold">
            {{ $t('home.pricing.getStartedToday') }} →
          </RouterLink>
        </div>

      </div>
    </div>
  </section>
</template>

<script setup>
// Partner logos — served from /public, referenced at runtime so Vite doesn't
// try to resolve them as module imports during the build
const ocSolutionsLogo = '/oc-solutions-logo.png'

const barHeights = [40, 65, 30, 85, 60, 75, 45, 55, 90, 70, 50, 80]

const features = [
  { titleKey: 'home.features.multiLocationMgmt', descKey: 'home.features.multiLocationMgmtDesc', icon: 'bi bi-geo-alt-fill', bg: 'rgba(240,165,0,.12)', color: 'var(--gold)' },
  { titleKey: 'home.features.smartVideoFilter',  descKey: 'home.features.smartVideoFilterDesc',  icon: 'bi bi-funnel-fill',  bg: 'rgba(124,58,237,.12)', color: 'var(--purple2)' },
  { titleKey: 'home.features.secureScalable',    descKey: 'home.features.secureScalableDesc,',   icon: 'bi bi-shield-check', bg: 'rgba(52,211,153,.12)', color: '#34d399' }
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
  { value: '500+',  labelKey: 'home.stats.businesses500' },
  { value: '10K+',  labelKey: 'home.stats.videos10k' },
  { value: '50K+',  labelKey: 'home.stats.views50k' },
  { value: '99.9%', labelKey: 'home.stats.uptime' }
]
</script>

<style scoped>
/* Hero extras */
.hero-badge {
  display: inline-flex; align-items: center; gap: 8px;
  background: rgba(124,58,237,.12); border: 1px solid rgba(124,58,237,.25);
  border-radius: 50px; padding: 6px 16px; font-size: .78rem; font-weight: 600;
  color: var(--purple2);
}
.badge-dot { width: 7px; height: 7px; border-radius: 50%; background: var(--purple2); animation: pulse 2s infinite; }
@keyframes pulse { 0%,100%{opacity:1} 50%{opacity:.4} }
.hero-em { font-style: normal; color: var(--gold); }
.hero-sub { font-size: 1.05rem; color: var(--muted); line-height: 1.8; max-width: 480px; }
.btn-ghost-hero {
  background: rgba(255,255,255,.04); border: 1px solid var(--border2);
  color: var(--text); border-radius: 50px; transition: all .2s;
}
.btn-ghost-hero:hover { background: rgba(255,255,255,.09); color: #fff; }

/* Hero visual card */
.hero-visual-card {
  background: var(--bg2); border: 1px solid var(--border);
  border-radius: 20px; padding: 1.5rem;
  box-shadow: 0 32px 80px rgba(0,0,0,.5);
}
.hvc-header { display:flex; align-items:center; gap:6px; margin-bottom:1.25rem; }
.hvc-dot { width:10px; height:10px; border-radius:50%; }
.hvc-dot.r{background:#ff5f57;} .hvc-dot.y{background:#febc2e;} .hvc-dot.g{background:#28c840;}
.hvc-title { font-size:.78rem; font-weight:700; color:var(--muted); margin-left:6px; flex:1; }
.hvc-live { font-size:.68rem; font-weight:700; color:#34d399; }
.hvc-stats { display:grid; grid-template-columns:1fr 1fr 1fr; gap:10px; margin-bottom:12px; }
.hvc-stat { background:var(--bg3); border:1px solid var(--border); border-radius:10px; padding:.9rem; text-align:center; }
.hvc-num { font-size:1.5rem; font-weight:800; color:var(--gold); letter-spacing:-1px; }
.hvc-lbl { font-size:.65rem; color:var(--muted); font-weight:600; margin-top:2px; }
.hvc-video { background:var(--bg3); border:1px solid var(--border); border-radius:10px; padding:.9rem; margin-bottom:12px; height:80px; display:flex; align-items:center; justify-content:center; position:relative; overflow:hidden; }
.hvc-icon { font-size:2rem; color:var(--border); position:relative; z-index:1; }
.hvc-glow { position:absolute; bottom:-10px; left:50%; transform:translateX(-50%); width:80px; height:60px; border-radius:50%; background:rgba(240,165,0,.1); filter:blur(16px); }
.hvc-tag { position:absolute; top:8px; left:8px; background:rgba(240,165,0,.15); border:1px solid rgba(240,165,0,.25); border-radius:5px; padding:2px 8px; font-size:.62rem; font-weight:700; color:var(--gold); }
.hvc-dur { position:absolute; bottom:8px; right:8px; background:rgba(0,0,0,.7); border-radius:5px; padding:2px 7px; font-size:.62rem; color:#fff; font-weight:600; }
.hvc-bars { display:flex; align-items:flex-end; gap:5px; height:44px; }
.hvc-bar { flex:1; border-radius:3px 3px 0 0; background:rgba(240,165,0,.15); transition:background .2s; }
.hvc-bar.hi { background:var(--gold); }

/* Stats band */
.stats-band { background:linear-gradient(135deg, rgba(124,58,237,.18), rgba(240,165,0,.1)); border-top:1px solid rgba(124,58,237,.25); border-bottom:1px solid rgba(240,165,0,.15); }
.stat-band-item { padding: 2.5rem 1.5rem; text-align:center; border-right:1px solid var(--border); }
.stat-band-item:last-child { border-right:none; }
.sbi-num { font-size:2.2rem; font-weight:900; color:var(--gold); letter-spacing:-1px; }
.sbi-lbl { font-size:.75rem; color:var(--muted); font-weight:600; margin-top:4px; text-transform:uppercase; letter-spacing:.5px; }

/* Sections */
.py-6 { padding: 5rem 0; }
.section-eyebrow { font-size:.72rem; font-weight:700; letter-spacing:3px; text-transform:uppercase; color:var(--gold); margin-bottom:.75rem; }
.section-title { font-size:clamp(1.8rem,3vw,2.6rem); font-weight:800; letter-spacing:-1px; color:#fff; margin-bottom:.5rem; }
.section-sub { color:var(--muted); font-size:.95rem; max-width:480px; margin:0 auto; }

/* Feature cards */
.feat-card { background:var(--bg2); border:1px solid var(--border); border-radius:var(--radius); padding:2rem; transition:all .2s; }
.feat-card:hover { border-color:rgba(240,165,0,.2); transform:translateY(-4px); box-shadow:0 20px 60px rgba(0,0,0,.4); }
.feat-icon-wrap { width:52px; height:52px; border-radius:14px; display:flex; align-items:center; justify-content:center; font-size:1.4rem; margin-bottom:1.2rem; }
.feat-title { font-size:.95rem; font-weight:700; color:#fff; margin-bottom:8px; }
.feat-desc { font-size:.82rem; color:var(--muted); line-height:1.7; margin:0; }

/* Partners */
.partners-section { background: var(--bg1); border-top: 1px solid var(--border); }
.partners-grid { display: flex; flex-wrap: wrap; justify-content: center; gap: 2rem; margin-top: 1rem; }
.partner-card {
  background: var(--bg2); border: 1px solid var(--border);
  border-radius: 20px; padding: 2rem 2.5rem;
  display: flex; flex-direction: column; align-items: center; gap: 1rem;
  width: 260px; transition: all .25s;
}
.partner-card:hover { border-color: rgba(240,165,0,.35); transform: translateY(-4px); box-shadow: 0 20px 60px rgba(0,0,0,.4); }
.partner-logo-wrap {
  width: 120px; height: 120px; border-radius: 18px;
  background: #fff; display: flex; align-items: center; justify-content: center;
  overflow: hidden; padding: 10px;
}
.partner-logo { width: 100%; height: 100%; object-fit: contain; }
.partner-info { text-align: center; }
.partner-name { font-size: 1.05rem; font-weight: 800; color: #fff; margin: 0; }
.partner-tagline { font-size: .78rem; color: var(--muted); font-weight: 600; letter-spacing: 1px; text-transform: uppercase; margin: 2px 0 0; }
.partner-socials { display: flex; gap: .75rem; }
.partner-social-btn {
  width: 38px; height: 38px; border-radius: 50%;
  background: rgba(255,255,255,.06); border: 1px solid var(--border2);
  display: flex; align-items: center; justify-content: center;
  color: var(--muted); font-size: 1rem; transition: all .2s; text-decoration: none;
}
.partner-social-btn:hover { background: rgba(240,165,0,.15); border-color: rgba(240,165,0,.4); color: var(--gold); }

/* Pricing grid */
.pricing-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(270px, 1fr));
  gap: 1.5rem;
  max-width: 960px;
  margin: 0 auto;
  text-align: left;
}
.plan-card {
  background: var(--bg3); border: 1px solid var(--border);
  border-radius: 20px; padding: 2rem;
  display: flex; flex-direction: column; position: relative;
  transition: all .25s;
}
.plan-card:hover { border-color: rgba(240,165,0,.3); transform: translateY(-3px); box-shadow: 0 20px 60px rgba(0,0,0,.35); }
.plan-card--featured {
  background: linear-gradient(145deg, rgba(124,58,237,.14), rgba(240,165,0,.06));
  border-color: rgba(124,58,237,.4);
}
.plan-badge {
  position: absolute; top: -14px; left: 50%; transform: translateX(-50%);
  background: var(--gold); color: #000; font-size: .7rem; font-weight: 800;
  letter-spacing: 1.5px; text-transform: uppercase; padding: 4px 14px; border-radius: 50px;
  white-space: nowrap;
}
.plan-label { font-size: .72rem; font-weight: 700; letter-spacing: 2px; text-transform: uppercase; color: var(--muted); margin-bottom: .75rem; }
.plan-savings-badge {
  display: inline-block; font-size: .7rem; font-weight: 700; letter-spacing: 1px;
  text-transform: uppercase; background: rgba(52,211,153,.15); color: #34d399;
  border: 1px solid rgba(52,211,153,.3); border-radius: 50px; padding: 3px 10px; margin-bottom: .75rem;
}
.plan-savings-badge--purple { background: rgba(124,58,237,.15); color: var(--purple2); border-color: rgba(124,58,237,.3); }
.plan-price { display: flex; align-items: baseline; gap: 2px; margin-bottom: .4rem; }
.plan-currency { font-size: 1.4rem; font-weight: 700; color: var(--gold); line-height: 1; }
.plan-amount { font-size: 3.2rem; font-weight: 900; color: #fff; letter-spacing: -2px; line-height: 1; }
.plan-cents { font-size: 1.6rem; letter-spacing: 0; }
.plan-per { font-size: .9rem; color: var(--muted); font-weight: 400; margin-left: 4px; }
.plan-desc { color: var(--muted); font-size: .82rem; margin-bottom: 1rem; }
.plan-total { font-size: .82rem; color: var(--muted); margin: 0 0 2px; }
.plan-normal { font-size: .78rem; color: var(--muted); margin-bottom: 1.2rem; opacity: .7; }
.plan-normal s { color: var(--muted); }
.pricing-features { list-style:none; padding:0; display:flex; flex-direction:column; gap:10px; }
.pricing-features li { display:flex; align-items:center; gap:10px; font-size:.85rem; color:var(--text); }
.check-icon { color:var(--gold); font-weight:900; flex-shrink: 0; }
</style>
