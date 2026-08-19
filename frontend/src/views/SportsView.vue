<template>
  <div class="sp-root">
    <!-- Football pitch SVG background -->
    <div class="sp-pitch-bg" aria-hidden="true">
      <svg class="sp-pitch-svg" viewBox="0 0 1050 680" preserveAspectRatio="xMidYMid slice">
        <defs>
          <filter id="sp-glow">
            <feGaussianBlur stdDeviation="3.5" result="blur"/>
            <feMerge><feMergeNode in="blur"/><feMergeNode in="SourceGraphic"/></feMerge>
          </filter>
        </defs>
        <g filter="url(#sp-glow)" stroke="#00e676" fill="none" stroke-width="1.5" opacity=".18">
          <rect x="40" y="40" width="970" height="600"/>
          <line x1="525" y1="40" x2="525" y2="640"/>
          <circle cx="525" cy="340" r="91.5"/>
          <circle cx="525" cy="340" r="4" fill="#00e676"/>
          <rect x="40" y="232" width="132" height="216"/>
          <rect x="40" y="276" width="55" height="128"/>
          <rect x="878" y="232" width="132" height="216"/>
          <rect x="955" y="276" width="55" height="128"/>
          <path d="M40 232 a91.5 91.5 0 0 1 0 216" stroke-dasharray="4 6"/>
          <path d="M1010 232 a91.5 91.5 0 0 0 0 216" stroke-dasharray="4 6"/>
          <circle cx="40" cy="340" r="2" fill="#00e676"/>
          <circle cx="1010" cy="340" r="2" fill="#00e676"/>
          <circle cx="217" cy="340" r="2" fill="#00e676"/>
          <circle cx="833" cy="340" r="2" fill="#00e676"/>
          <path d="M488 40 Q525 80 562 40"/>
          <path d="M488 640 Q525 600 562 640"/>
        </g>
      </svg>
    </div>

    <!-- Canvas particles -->
    <canvas ref="canvasEl" class="sp-canvas"></canvas>

    <!-- Scan line -->
    <div class="sp-scan" aria-hidden="true"></div>

    <!-- Hero -->
    <section class="sp-hero">
      <div class="container position-relative" style="z-index:2;">
        <div class="row align-items-center">
          <div class="col-lg-7">
            <div class="sp-badge mb-4">
              <span class="sp-rec-dot"></span>
              {{ $t('sports.hero.badge') }}
            </div>
            <h1 class="sp-h1">
              {{ $t('sports.hero.h1') }}<br>
              <em class="sp-em">{{ $t('sports.hero.h1em') }}</em>
            </h1>
            <p class="sp-sub mb-5">{{ $t('sports.hero.sub') }}</p>
            <div class="d-flex gap-3 flex-wrap">
              <RouterLink to="/videos" class="sp-btn-primary">{{ $t('sports.hero.cta1') }}</RouterLink>
              <RouterLink to="/register" class="sp-btn-ghost">{{ $t('sports.hero.cta2') }}</RouterLink>
            </div>
          </div>
          <div class="col-lg-5 d-none d-lg-block">
            <!-- Camera HUD -->
            <div class="sp-cam-hud">
              <div class="sp-cam-corners"></div>
              <div class="sp-cam-header">
                <span class="sp-cam-recdot"></span>REC
                <span class="sp-cam-spacer"></span>
                CAM 01 · CAMPO SUR
              </div>
              <div class="sp-cam-body">
                <div class="sp-cam-pitch-mini">
                  <div class="sp-cam-player" v-for="i in 6" :key="i" :style="playerPos(i)"></div>
                </div>
              </div>
              <div class="sp-cam-footer">
                <span>{{ clock }}</span>
                <span class="ms-auto">1080p · 60fps</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Stats band -->
    <section class="sp-stats-band">
      <div class="container">
        <div class="sp-stats-grid">
          <div class="sp-stat" v-for="s in stats" :key="s.label">
            <div class="sp-stat-val">{{ s.val }}</div>
            <div class="sp-stat-lbl">{{ $t(s.key) }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- How it works -->
    <section class="sp-how">
      <div class="container">
        <div class="sp-eyebrow">{{ $t('sports.how.eyebrow') }}</div>
        <h2 class="sp-title">{{ $t('sports.how.title') }}</h2>
        <p class="sp-section-sub">{{ $t('sports.how.sub') }}</p>
        <div class="sp-steps">
          <div class="sp-step">
            <div class="sp-step-num">01</div>
            <h3 class="sp-step-t">{{ $t('sports.how.s1t') }}</h3>
            <p class="sp-step-d">{{ $t('sports.how.s1d') }}</p>
          </div>
          <div class="sp-step-arrow">→</div>
          <div class="sp-step">
            <div class="sp-step-num">02</div>
            <h3 class="sp-step-t">{{ $t('sports.how.s2t') }}</h3>
            <p class="sp-step-d">{{ $t('sports.how.s2d') }}</p>
          </div>
          <div class="sp-step-arrow">→</div>
          <div class="sp-step">
            <div class="sp-step-num">03</div>
            <h3 class="sp-step-t">{{ $t('sports.how.s3t') }}</h3>
            <p class="sp-step-d">{{ $t('sports.how.s3d') }}</p>
          </div>
        </div>
      </div>
    </section>

    <!-- Features -->
    <section class="sp-features">
      <div class="container">
        <div class="sp-eyebrow">{{ $t('home.features.title') }}</div>
        <h2 class="sp-title">{{ $t('home.features.subtitle') }}</h2>
        <div class="sp-feat-grid">
          <div class="sp-feat-card" v-for="f in features" :key="f.titleKey">
            <div class="sp-feat-icon">{{ f.icon }}</div>
            <h3 class="sp-feat-t">{{ $t(f.titleKey) }}</h3>
            <p class="sp-feat-d">{{ $t(f.descKey) }}</p>
          </div>
        </div>
      </div>
    </section>

    <!-- Pricing -->
    <section class="sp-pricing">
      <div class="container">
        <div class="sp-eyebrow">{{ $t('home.pricing.title') }}</div>
        <h2 class="sp-title">{{ $t('home.pricing.subtitle') }}</h2>
        <p class="sp-section-sub">{{ $t('home.pricing.everythingForBusiness') }}</p>
        <div class="sp-plan-solo">
          <div class="sp-plan-badge-top">{{ $t('home.pricing.mostPopular') }}</div>
          <div class="sp-plan-price-big">$40<span class="sp-plan-per">{{ $t('home.pricing.perMonth') }}</span></div>
          <p class="sp-plan-bill-note">{{ $t('home.pricing.billedMonthly') }}</p>
          <ul class="sp-plan-feats-list">
            <li v-for="fk in planFeatureKeys" :key="fk">
              <span class="sp-check">✓</span>{{ $t(`home.planFeatures.${fk}`) }}
            </li>
          </ul>
          <RouterLink to="/register" class="sp-btn-primary d-inline-block mt-4">
            {{ $t('home.pricing.subscribe') }}
          </RouterLink>
        </div>
      </div>
    </section>

    <!-- CTA -->
    <section class="sp-cta">
      <div class="container text-center">
        <h2 class="sp-cta-title">{{ $t('sports.cta.title') }}</h2>
        <p class="sp-cta-sub">{{ $t('sports.cta.sub') }}</p>
        <div class="d-flex justify-content-center gap-3 flex-wrap">
          <RouterLink to="/register" class="sp-btn-primary">{{ $t('sports.cta.btn1') }}</RouterLink>
          <RouterLink to="/businesses" class="sp-btn-ghost">{{ $t('sports.cta.btn2') }}</RouterLink>
        </div>
      </div>
    </section>
  </div>
</template>

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'
import { useProductStore } from '@/stores/product'

const productStore = useProductStore()
const canvasEl = ref(null)
const clock = ref('')
let raf = null
let clockInterval = null

const stats = [
  { val: '500+', key: 'home.stats.businesses' },
  { val: '10K+', key: 'home.stats.videos' },
  { val: '50K+', key: 'home.stats.views50k' },
  { val: '99.9%', key: 'home.stats.uptime' },
]

const features = [
  { icon: '📹', titleKey: 'home.features.multiLocation', descKey: 'home.features.multiLocationDesc' },
  { icon: '⚡', titleKey: 'home.features.smartFilter', descKey: 'home.features.smartFilterDesc' },
  { icon: '🔒', titleKey: 'home.features.security', descKey: 'home.features.securityDesc' },
  { icon: '🎬', titleKey: 'home.features.instantAccess', descKey: 'home.features.instantAccessDesc' },
]

const planFeatureKeys = ['unlimitedUploads', 'multipleLocations', 'advancedFiltering', 'businessDashboard', 'clientAccess', 'prioritySupport']

function playerPos(i) {
  const positions = [
    { top: '20%', left: '30%' },
    { top: '45%', left: '25%' },
    { top: '70%', left: '32%' },
    { top: '20%', left: '65%' },
    { top: '45%', left: '70%' },
    { top: '70%', left: '62%' },
  ]
  const p = positions[i - 1] || { top: '50%', left: '50%' }
  return { position: 'absolute', ...p }
}

onMounted(() => {
  productStore.setProduct('sports')
  clockInterval = setInterval(() => {
    clock.value = new Date().toTimeString().slice(0, 8)
  }, 1000)
  clock.value = new Date().toTimeString().slice(0, 8)

  const canvas = canvasEl.value
  if (!canvas) return
  const ctx = canvas.getContext('2d')
  const particles = []

  function resize() {
    canvas.width = canvas.offsetWidth
    canvas.height = canvas.offsetHeight
  }

  function init() {
    particles.length = 0
    for (let i = 0; i < 60; i++) {
      particles.push({
        x: Math.random() * canvas.width,
        y: canvas.height + Math.random() * 100,
        r: Math.random() * 1.5 + 0.5,
        vy: -(Math.random() * 0.6 + 0.2),
        vx: (Math.random() - 0.5) * 0.2,
        alpha: Math.random() * 0.4 + 0.1,
      })
    }
  }

  function draw() {
    ctx.clearRect(0, 0, canvas.width, canvas.height)
    for (const p of particles) {
      p.y += p.vy
      p.x += p.vx
      p.alpha -= 0.0008
      if (p.y < -10 || p.alpha <= 0) {
        p.y = canvas.height + 10
        p.x = Math.random() * canvas.width
        p.alpha = Math.random() * 0.4 + 0.1
      }
      ctx.beginPath()
      ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2)
      ctx.fillStyle = '#00e676'
      ctx.globalAlpha = p.alpha
      ctx.fill()
    }
    ctx.globalAlpha = 1
    raf = requestAnimationFrame(draw)
  }

  const ro = new ResizeObserver(() => { resize(); init() })
  ro.observe(canvas.parentElement || canvas)
  resize(); init(); draw()

  onUnmounted(() => {
    cancelAnimationFrame(raf)
    clearInterval(clockInterval)
    ro.disconnect()
  })
})
</script>

<style scoped>
:root { --sp-acc: #00e676; --sp-bg: #040804; }

.sp-root {
  min-height: 100vh;
  background: #040804;
  color: #d0edd0;
  position: relative;
  overflow-x: hidden;
}

/* Pitch background */
.sp-pitch-bg {
  position: fixed;
  inset: 0;
  pointer-events: none;
  z-index: 0;
}
.sp-pitch-svg {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

/* Canvas */
.sp-canvas {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  z-index: 1;
  opacity: .5;
}

/* Scan line */
.sp-scan {
  position: fixed;
  left: 0; right: 0;
  height: 1px;
  background: linear-gradient(90deg, transparent, rgba(0,230,118,.4), transparent);
  z-index: 2;
  pointer-events: none;
  animation: scan 9s linear infinite;
}
@keyframes scan {
  0% { top: -1px; }
  100% { top: 100vh; }
}

/* Hero */
.sp-hero {
  padding: 100px 0 60px;
  position: relative;
  z-index: 3;
}
.sp-badge {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: .75rem;
  letter-spacing: .12em;
  text-transform: uppercase;
  color: #00e676;
  font-weight: 600;
  background: rgba(0,230,118,.08);
  border: 1px solid rgba(0,230,118,.2);
  padding: 6px 14px;
  border-radius: 50px;
}
.sp-rec-dot {
  width: 7px; height: 7px;
  background: #00e676;
  border-radius: 50%;
  animation: blink 1.2s ease-in-out infinite;
}
@keyframes blink { 0%,100% { opacity:1 } 50% { opacity:.2 } }

.sp-h1 {
  font-size: clamp(2.4rem, 6vw, 4.2rem);
  font-weight: 800;
  color: #e8f5e8;
  line-height: 1.1;
  margin-bottom: 1.2rem;
}
.sp-em { font-style: normal; color: #00e676; }
.sp-sub { font-size: 1.05rem; color: #9ab89a; line-height: 1.7; max-width: 540px; }

.sp-btn-primary {
  display: inline-block;
  padding: 14px 32px;
  background: #00e676;
  color: #000;
  font-weight: 700;
  border-radius: 50px;
  text-decoration: none;
  transition: transform .2s, box-shadow .2s;
  font-size: .95rem;
}
.sp-btn-primary:hover { transform: translateY(-2px); box-shadow: 0 10px 30px rgba(0,230,118,.4); }
.sp-btn-ghost {
  display: inline-block;
  padding: 14px 32px;
  border: 1.5px solid rgba(0,230,118,.4);
  color: #00e676;
  font-weight: 600;
  border-radius: 50px;
  text-decoration: none;
  transition: background .2s, border-color .2s;
  font-size: .95rem;
}
.sp-btn-ghost:hover { background: rgba(0,230,118,.08); border-color: #00e676; }

/* Camera HUD */
.sp-cam-hud {
  border: 1px solid rgba(0,230,118,.3);
  border-radius: 12px;
  background: rgba(4,8,4,.85);
  backdrop-filter: blur(12px);
  padding: 0;
  overflow: hidden;
  font-family: 'Courier New', monospace;
}
.sp-cam-header {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 14px;
  background: rgba(0,230,118,.06);
  border-bottom: 1px solid rgba(0,230,118,.2);
  font-size: .72rem;
  color: #00e676;
  letter-spacing: .08em;
}
.sp-cam-recdot {
  width: 6px; height: 6px;
  background: #f44;
  border-radius: 50%;
  animation: blink 1s infinite;
}
.sp-cam-spacer { flex: 1; }
.sp-cam-body { height: 200px; position: relative; background: rgba(0,0,0,.4); overflow: hidden; }
.sp-cam-pitch-mini {
  position: absolute;
  inset: 10px;
  border: 1px solid rgba(0,230,118,.15);
  border-radius: 4px;
}
.sp-cam-player {
  width: 8px; height: 8px;
  background: #00e676;
  border-radius: 50%;
  box-shadow: 0 0 6px #00e676;
}
.sp-cam-corners {
  position: absolute;
  inset: 0;
  pointer-events: none;
}
.sp-cam-footer {
  display: flex;
  padding: 8px 14px;
  font-size: .68rem;
  color: rgba(0,230,118,.6);
  background: rgba(0,230,118,.04);
  border-top: 1px solid rgba(0,230,118,.15);
}

/* Stats band */
.sp-stats-band {
  position: relative; z-index: 3;
  padding: 40px 0;
  background: rgba(0,230,118,.04);
  border-top: 1px solid rgba(0,230,118,.1);
  border-bottom: 1px solid rgba(0,230,118,.1);
}
.sp-stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: 20px;
  text-align: center;
}
.sp-stat-val { font-size: 2rem; font-weight: 800; color: #00e676; font-variant-numeric: tabular-nums; }
.sp-stat-lbl { font-size: .8rem; color: #7aad7a; margin-top: 4px; }

/* How it works */
.sp-how {
  padding: 80px 0;
  position: relative; z-index: 3;
  text-align: center;
}
.sp-eyebrow {
  font-size: .72rem;
  letter-spacing: .14em;
  text-transform: uppercase;
  color: #00e676;
  font-weight: 700;
  margin-bottom: 12px;
}
.sp-title { font-size: clamp(1.6rem, 4vw, 2.2rem); font-weight: 700; color: #e8f5e8; margin-bottom: 12px; }
.sp-section-sub { color: #7aad7a; font-size: .9rem; margin-bottom: 48px; }

.sp-steps {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 16px;
}
.sp-step {
  background: rgba(0,230,118,.05);
  border: 1px solid rgba(0,230,118,.15);
  border-radius: 16px;
  padding: 32px 28px;
  max-width: 260px;
  text-align: center;
}
.sp-step-num { font-size: 2.5rem; font-weight: 900; color: rgba(0,230,118,.2); line-height: 1; margin-bottom: 12px; }
.sp-step-t { font-size: 1rem; font-weight: 700; color: #e8f5e8; margin-bottom: 8px; }
.sp-step-d { font-size: .85rem; color: #7aad7a; }
.sp-step-arrow { font-size: 1.5rem; color: rgba(0,230,118,.3); flex-shrink: 0; }

/* Features */
.sp-features { padding: 80px 0; position: relative; z-index: 3; text-align: center; }
.sp-feat-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 20px;
  margin-top: 48px;
}
.sp-feat-card {
  background: rgba(0,230,118,.04);
  border: 1px solid rgba(0,230,118,.12);
  border-radius: 16px;
  padding: 32px 24px;
  transition: transform .2s, border-color .2s;
}
.sp-feat-card:hover { transform: translateY(-4px); border-color: rgba(0,230,118,.3); }
.sp-feat-icon { font-size: 2rem; margin-bottom: 16px; }
.sp-feat-t { font-size: 1rem; font-weight: 700; color: #e8f5e8; margin-bottom: 8px; }
.sp-feat-d { font-size: .85rem; color: #7aad7a; }

/* Pricing */
.sp-pricing { padding: 80px 0; position: relative; z-index: 3; text-align: center; }
.sp-plan-solo {
  max-width: 440px;
  margin: 48px auto 0;
  background: rgba(0,230,118,.05);
  border: 1px solid rgba(0,230,118,.25);
  border-radius: 20px;
  padding: 40px 36px;
  position: relative;
}
.sp-plan-badge-top {
  display: inline-block;
  background: #00e676;
  color: #000;
  font-size: .72rem;
  font-weight: 700;
  padding: 4px 16px;
  border-radius: 50px;
  margin-bottom: 20px;
}
.sp-plan-price-big { font-size: 3.5rem; font-weight: 800; color: #e8f5e8; line-height: 1; }
.sp-plan-per { font-size: 1rem; color: #7aad7a; font-weight: 400; }
.sp-plan-bill-note { font-size: .8rem; color: #5a8a5a; margin: 8px 0 20px; }
.sp-plan-feats-list { list-style: none; padding: 0; margin: 0; text-align: left; }
.sp-plan-feats-list li { display: flex; align-items: flex-start; gap: 8px; font-size: .88rem; color: #9ab89a; margin-bottom: 12px; }
.sp-check { color: #00e676; flex-shrink: 0; font-weight: 700; }

/* CTA */
.sp-cta {
  padding: 100px 0 120px;
  position: relative; z-index: 3;
}
.sp-cta-title { font-size: clamp(1.8rem, 4vw, 2.6rem); font-weight: 800; color: #e8f5e8; margin-bottom: 16px; }
.sp-cta-sub { color: #7aad7a; font-size: .95rem; margin-bottom: 36px; }
</style>
