<template>
  <div class="em-root">
    <canvas ref="canvasEl" class="em-canvas"></canvas>

    <!-- Hero -->
    <section class="em-hero">
      <div class="container position-relative" style="z-index:2;">
        <div class="row align-items-center g-5">
          <div class="col-lg-6">
            <div class="em-tag">{{ $t('empresas.hero.tag') }}</div>
            <h1 class="em-h1">
              {{ $t('empresas.hero.h1') }}<br>
              <span class="em-acc">{{ $t('empresas.hero.h1acc') }}</span>
            </h1>
            <p class="em-desc">{{ $t('empresas.hero.desc') }}</p>
            <div class="d-flex gap-3 flex-wrap mt-5">
              <RouterLink to="/register" class="em-btn-primary">{{ $t('empresas.hero.cta1') }}</RouterLink>
              <a href="#features" class="em-btn-ghost">{{ $t('empresas.hero.cta2') }}</a>
            </div>
            <div class="em-hero-stats">
              <div class="em-hstat">
                <span class="em-hstat-v">{{ $t('empresas.hero.s1v') }}</span>
                <span class="em-hstat-l">{{ $t('empresas.hero.s1l') }}</span>
              </div>
              <div class="em-hdivider"></div>
              <div class="em-hstat">
                <span class="em-hstat-v">{{ $t('empresas.hero.s2v') }}<small>%</small></span>
                <span class="em-hstat-l">{{ $t('empresas.hero.s2l') }}</span>
              </div>
              <div class="em-hdivider"></div>
              <div class="em-hstat">
                <span class="em-hstat-v">{{ $t('empresas.hero.s3v') }}<small>h</small></span>
                <span class="em-hstat-l">{{ $t('empresas.hero.s3l') }}</span>
              </div>
            </div>
          </div>
          <div class="col-lg-6 d-none d-lg-flex justify-content-center">
            <!-- Shield -->
            <div class="em-shield-wrap">
              <div class="em-ring em-ring-1"></div>
              <div class="em-ring em-ring-2"></div>
              <div class="em-ring em-ring-3"></div>
              <svg class="em-shield-svg" viewBox="0 0 200 230" fill="none">
                <path class="em-shield-path"
                  d="M100 8L16 44v64c0 52 36 100 84 116 48-16 84-64 84-116V44L100 8z"
                  stroke="#3b82f6" stroke-width="3" fill="none"/>
                <path d="M100 28L30 58v50c0 40 28 77 70 90 42-13 70-50 70-90V58L100 28z"
                  stroke="#3b82f6" stroke-width="1.5" fill="rgba(59,130,246,.06)"/>
                <path d="M72 116l18 18 38-38" stroke="#3b82f6" stroke-width="4"
                  stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
              <div class="em-shield-badge em-sb-1">AES-256</div>
              <div class="em-shield-badge em-sb-2">1080p HD</div>
              <div class="em-shield-badge em-sb-3">24/7</div>
              <div class="em-shield-badge em-sb-4">Cloud</div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Logo marquee -->
    <div class="em-marquee-wrap">
      <div class="em-marquee">
        <span v-for="l in marqueeLogos" :key="l" class="em-logo-pill">{{ l }}</span>
        <span v-for="l in marqueeLogos" :key="'b'+l" class="em-logo-pill" aria-hidden="true">{{ l }}</span>
      </div>
    </div>

    <!-- Features -->
    <section class="em-features" id="features">
      <div class="container">
        <div class="row align-items-start g-5">
          <div class="col-lg-4">
            <div class="em-sticky-head">
              <div class="em-eyebrow">{{ $t('empresas.features.eyebrow') }}</div>
              <h2 class="em-section-title">{{ $t('empresas.features.title') }}</h2>
              <p class="em-section-sub">{{ $t('empresas.features.sub') }}</p>
            </div>
          </div>
          <div class="col-lg-8">
            <div class="em-feat-list">
              <div class="em-feat" v-for="f in featureKeys" :key="f.t">
                <div class="em-feat-dot"></div>
                <div>
                  <div class="em-feat-t">{{ $t(f.t) }}</div>
                  <div class="em-feat-d">{{ $t(f.d) }}</div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Metrics -->
    <section class="em-metrics">
      <div class="container">
        <div class="em-eyebrow text-center">{{ $t('empresas.metrics.eyebrow') }}</div>
        <h2 class="em-section-title text-center mb-5">{{ $t('empresas.metrics.title') }}</h2>
        <div class="em-metrics-grid">
          <div class="em-metric">
            <div class="em-metric-v">{{ $t('empresas.metrics.m1v') }}<small>%</small></div>
            <div class="em-metric-l">{{ $t('empresas.metrics.m1l') }}</div>
          </div>
          <div class="em-metric">
            <div class="em-metric-v">{{ $t('empresas.metrics.m2v') }}+</div>
            <div class="em-metric-l">{{ $t('empresas.metrics.m2l') }}</div>
          </div>
          <div class="em-metric">
            <div class="em-metric-v">{{ $t('empresas.metrics.m3v') }}+</div>
            <div class="em-metric-l">{{ $t('empresas.metrics.m3l') }}</div>
          </div>
          <div class="em-metric">
            <div class="em-metric-v">{{ $t('empresas.metrics.m4v') }}<small>h</small></div>
            <div class="em-metric-l">{{ $t('empresas.metrics.m4l') }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- Testimonials -->
    <section class="em-testi">
      <div class="container">
        <div class="em-eyebrow text-center">{{ $t('empresas.testi.eyebrow') }}</div>
        <h2 class="em-section-title text-center mb-5">{{ $t('empresas.testi.title') }}</h2>
        <div class="em-testi-grid">
          <div
            v-for="t in testiKeys"
            :key="t.q"
            class="em-testi-card"
            @mousemove="tiltCard($event)"
            @mouseleave="resetTilt($event)"
          >
            <div class="em-testi-stars">★★★★★</div>
            <p class="em-testi-q">{{ $t(t.q) }}</p>
            <div class="em-testi-author">
              <div class="em-testi-avatar">{{ $t(t.n).charAt(0) }}</div>
              <div>
                <div class="em-testi-name">{{ $t(t.n) }}</div>
                <div class="em-testi-role">{{ $t(t.r) }}</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- CTA / Demo form -->
    <section class="em-cta">
      <div class="container">
        <div class="em-cta-box">
          <h2 class="em-cta-title">{{ $t('empresas.cta.title') }}</h2>
          <p class="em-cta-sub">{{ $t('empresas.cta.sub') }}</p>
          <div class="em-demo-form">
            <input
              v-model="demoEmail"
              type="email"
              class="em-demo-input"
              placeholder="correo@empresa.com"
            />
            <RouterLink to="/register" class="em-demo-btn">{{ $t('empresas.cta.btn') }}</RouterLink>
          </div>
          <p class="em-cta-note">{{ $t('empresas.cta.note') }}</p>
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
const demoEmail = ref('')
let raf = null

const marqueeLogos = [
  'Corporación Norte', 'Supermercados El Sol', 'Almacenes CR', 'Grupo Industrial',
  'Farmacias Vida', 'Banca Tica', 'Hotel Gran Vista', 'Distribuidora Central',
]

const featureKeys = [
  { t: 'empresas.features.f1t', d: 'empresas.features.f1d' },
  { t: 'empresas.features.f2t', d: 'empresas.features.f2d' },
  { t: 'empresas.features.f3t', d: 'empresas.features.f3d' },
  { t: 'empresas.features.f4t', d: 'empresas.features.f4d' },
  { t: 'empresas.features.f5t', d: 'empresas.features.f5d' },
  { t: 'empresas.features.f6t', d: 'empresas.features.f6d' },
]

const testiKeys = [
  { q: 'empresas.testi.t1q', n: 'empresas.testi.t1n', r: 'empresas.testi.t1r' },
  { q: 'empresas.testi.t2q', n: 'empresas.testi.t2n', r: 'empresas.testi.t2r' },
  { q: 'empresas.testi.t3q', n: 'empresas.testi.t3n', r: 'empresas.testi.t3r' },
]

function tiltCard(e) {
  const card = e.currentTarget
  const r = card.getBoundingClientRect()
  const x = ((e.clientX - r.left) / r.width - 0.5) * 14
  const y = ((e.clientY - r.top) / r.height - 0.5) * -14
  card.style.transform = `perspective(700px) rotateX(${y}deg) rotateY(${x}deg) translateY(-4px)`
}

function resetTilt(e) {
  e.currentTarget.style.transform = ''
}

onMounted(() => {
  productStore.setProduct('empresas')
  const canvas = canvasEl.value
  if (!canvas) return
  const ctx = canvas.getContext('2d')
  const nodes = []

  function resize() {
    canvas.width = canvas.offsetWidth
    canvas.height = canvas.offsetHeight
    nodes.length = 0
    const count = Math.floor((canvas.width * canvas.height) / 12000)
    for (let i = 0; i < count; i++) {
      nodes.push({
        x: Math.random() * canvas.width,
        y: Math.random() * canvas.height,
        vx: (Math.random() - 0.5) * 0.35,
        vy: (Math.random() - 0.5) * 0.35,
      })
    }
  }

  function draw() {
    ctx.clearRect(0, 0, canvas.width, canvas.height)
    for (const n of nodes) {
      n.x += n.vx
      n.y += n.vy
      if (n.x < 0 || n.x > canvas.width) n.vx *= -1
      if (n.y < 0 || n.y > canvas.height) n.vy *= -1
      ctx.beginPath()
      ctx.arc(n.x, n.y, 1.5, 0, Math.PI * 2)
      ctx.fillStyle = 'rgba(59,130,246,.5)'
      ctx.fill()
    }
    for (let i = 0; i < nodes.length; i++) {
      for (let j = i + 1; j < nodes.length; j++) {
        const dx = nodes[i].x - nodes[j].x
        const dy = nodes[i].y - nodes[j].y
        const d = Math.sqrt(dx * dx + dy * dy)
        if (d < 150) {
          ctx.beginPath()
          ctx.moveTo(nodes[i].x, nodes[i].y)
          ctx.lineTo(nodes[j].x, nodes[j].y)
          ctx.strokeStyle = `rgba(59,130,246,${0.12 * (1 - d / 150)})`
          ctx.lineWidth = 1
          ctx.stroke()
        }
      }
    }
    raf = requestAnimationFrame(draw)
  }

  const ro = new ResizeObserver(resize)
  ro.observe(canvas.parentElement || canvas)
  resize()
  draw()

  onUnmounted(() => { cancelAnimationFrame(raf); ro.disconnect() })
})
</script>

<style scoped>
.em-root {
  min-height: 100vh;
  background: #04090f;
  color: #c8d4e4;
  position: relative;
  overflow-x: hidden;
}
.em-canvas {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  z-index: 0;
  opacity: .7;
}

/* Hero */
.em-hero { padding: 110px 0 60px; position: relative; z-index: 2; }
.em-tag {
  display: inline-block;
  font-size: .7rem;
  letter-spacing: .14em;
  text-transform: uppercase;
  color: #3b82f6;
  background: rgba(59,130,246,.08);
  border: 1px solid rgba(59,130,246,.2);
  padding: 5px 14px;
  border-radius: 50px;
  font-weight: 700;
  margin-bottom: 20px;
}
.em-h1 {
  font-size: clamp(2.4rem, 5.5vw, 4rem);
  font-weight: 800;
  color: #e8f0fc;
  line-height: 1.12;
  margin-bottom: 1.2rem;
}
.em-acc { color: #3b82f6; }
.em-desc { font-size: 1rem; color: #7a90b0; line-height: 1.7; max-width: 500px; }

.em-btn-primary {
  display: inline-block;
  padding: 14px 32px;
  background: #3b82f6;
  color: #fff;
  font-weight: 700;
  border-radius: 50px;
  text-decoration: none;
  transition: transform .2s, box-shadow .2s;
  font-size: .95rem;
}
.em-btn-primary:hover { transform: translateY(-2px); box-shadow: 0 10px 30px rgba(59,130,246,.4); }
.em-btn-ghost {
  display: inline-block;
  padding: 14px 32px;
  border: 1.5px solid rgba(59,130,246,.35);
  color: #60a5fa;
  font-weight: 600;
  border-radius: 50px;
  text-decoration: none;
  transition: background .2s;
  font-size: .95rem;
}
.em-btn-ghost:hover { background: rgba(59,130,246,.08); }

.em-hero-stats {
  display: flex;
  align-items: center;
  gap: 20px;
  margin-top: 40px;
}
.em-hstat { text-align: center; }
.em-hstat-v {
  display: block;
  font-size: 2rem;
  font-weight: 800;
  color: #3b82f6;
  font-variant-numeric: tabular-nums;
}
.em-hstat-v small { font-size: 1rem; }
.em-hstat-l { font-size: .75rem; color: #7a90b0; }
.em-hdivider { width: 1px; height: 40px; background: rgba(59,130,246,.2); }

/* Shield */
.em-shield-wrap {
  position: relative;
  width: 300px;
  height: 300px;
  display: flex;
  align-items: center;
  justify-content: center;
}
.em-ring {
  position: absolute;
  border-radius: 50%;
  border: 1px solid rgba(59,130,246,.15);
  animation: spin 20s linear infinite;
}
.em-ring-1 { width: 280px; height: 280px; }
.em-ring-2 { width: 220px; height: 220px; animation-direction: reverse; animation-duration: 15s; }
.em-ring-3 { width: 160px; height: 160px; animation-duration: 25s; }
@keyframes spin { to { transform: rotate(360deg); } }
.em-shield-svg { width: 160px; position: relative; z-index: 1; }
.em-shield-path { stroke-dasharray: 500; stroke-dashoffset: 500; animation: drawshield 2s ease .3s forwards; }
@keyframes drawshield { to { stroke-dashoffset: 0; } }

.em-shield-badge {
  position: absolute;
  background: rgba(59,130,246,.12);
  border: 1px solid rgba(59,130,246,.3);
  color: #60a5fa;
  font-size: .68rem;
  font-weight: 700;
  padding: 5px 10px;
  border-radius: 8px;
  white-space: nowrap;
}
.em-sb-1 { top: 10px; right: 10px; }
.em-sb-2 { top: 10px; left: 10px; }
.em-sb-3 { bottom: 10px; right: 20px; }
.em-sb-4 { bottom: 10px; left: 20px; }

/* Marquee */
.em-marquee-wrap {
  overflow: hidden;
  position: relative; z-index: 2;
  padding: 20px 0;
  background: rgba(59,130,246,.03);
  border-top: 1px solid rgba(59,130,246,.08);
  border-bottom: 1px solid rgba(59,130,246,.08);
}
.em-marquee {
  display: flex;
  gap: 16px;
  width: max-content;
  animation: lmove 22s linear infinite;
}
@keyframes lmove { to { transform: translateX(-50%); } }
.em-logo-pill {
  background: rgba(59,130,246,.06);
  border: 1px solid rgba(59,130,246,.15);
  color: #7a90b0;
  font-size: .78rem;
  padding: 6px 18px;
  border-radius: 50px;
  white-space: nowrap;
}

/* Features */
.em-features { padding: 90px 0; position: relative; z-index: 2; }
.em-eyebrow {
  font-size: .72rem;
  letter-spacing: .14em;
  text-transform: uppercase;
  color: #3b82f6;
  font-weight: 700;
  margin-bottom: 12px;
}
.em-section-title { font-size: clamp(1.6rem, 4vw, 2.2rem); font-weight: 700; color: #e8f0fc; margin-bottom: 12px; }
.em-section-sub { color: #7a90b0; font-size: .9rem; margin-bottom: 32px; line-height: 1.7; }
.em-sticky-head { position: sticky; top: 100px; }

.em-feat-list { display: flex; flex-direction: column; gap: 0; }
.em-feat {
  display: flex;
  gap: 16px;
  padding: 28px 0;
  border-bottom: 1px solid rgba(59,130,246,.08);
  transition: background .2s;
}
.em-feat:hover { background: rgba(59,130,246,.04); border-radius: 12px; padding-left: 12px; }
.em-feat-dot {
  width: 10px; height: 10px;
  background: #3b82f6;
  border-radius: 50%;
  margin-top: 6px;
  flex-shrink: 0;
  box-shadow: 0 0 8px rgba(59,130,246,.5);
}
.em-feat-t { font-size: 1rem; font-weight: 700; color: #e8f0fc; margin-bottom: 6px; }
.em-feat-d { font-size: .87rem; color: #7a90b0; line-height: 1.6; }

/* Metrics */
.em-metrics {
  padding: 80px 0;
  position: relative; z-index: 2;
  background: rgba(59,130,246,.03);
  border-top: 1px solid rgba(59,130,246,.08);
}
.em-metrics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
  gap: 20px;
}
.em-metric {
  text-align: center;
  padding: 32px 20px;
  background: rgba(59,130,246,.05);
  border: 1px solid rgba(59,130,246,.12);
  border-radius: 16px;
}
.em-metric-v { font-size: 2.5rem; font-weight: 800; color: #3b82f6; font-variant-numeric: tabular-nums; }
.em-metric-v small { font-size: 1.2rem; }
.em-metric-l { font-size: .8rem; color: #7a90b0; margin-top: 8px; }

/* Testimonials */
.em-testi { padding: 80px 0; position: relative; z-index: 2; }
.em-testi-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 20px;
}
.em-testi-card {
  background: rgba(255,255,255,.03);
  border: 1px solid rgba(59,130,246,.1);
  border-radius: 16px;
  padding: 28px;
  transition: transform .25s;
  transform-style: preserve-3d;
}
.em-testi-stars { color: #3b82f6; font-size: .9rem; margin-bottom: 14px; letter-spacing: 2px; }
.em-testi-q { font-size: .9rem; color: #c0cce0; line-height: 1.7; margin-bottom: 20px; font-style: italic; }
.em-testi-author { display: flex; align-items: center; gap: 12px; }
.em-testi-avatar {
  width: 40px; height: 40px;
  border-radius: 50%;
  background: rgba(59,130,246,.2);
  border: 1.5px solid rgba(59,130,246,.4);
  display: flex; align-items: center; justify-content: center;
  color: #60a5fa;
  font-weight: 700;
  font-size: .9rem;
  flex-shrink: 0;
}
.em-testi-name { font-size: .88rem; font-weight: 700; color: #e8f0fc; }
.em-testi-role { font-size: .75rem; color: #7a90b0; }

/* CTA */
.em-cta { padding: 80px 0 100px; position: relative; z-index: 2; }
.em-cta-box {
  max-width: 640px;
  margin: 0 auto;
  text-align: center;
  background: rgba(59,130,246,.05);
  border: 1px solid rgba(59,130,246,.15);
  border-radius: 24px;
  padding: 56px 40px;
}
.em-cta-title { font-size: clamp(1.6rem, 3.5vw, 2.2rem); font-weight: 800; color: #e8f0fc; margin-bottom: 12px; }
.em-cta-sub { color: #7a90b0; font-size: .9rem; margin-bottom: 32px; }
.em-demo-form { display: flex; gap: 10px; flex-wrap: wrap; justify-content: center; }
.em-demo-input {
  flex: 1;
  min-width: 220px;
  padding: 13px 18px;
  background: rgba(255,255,255,.06);
  border: 1px solid rgba(59,130,246,.25);
  border-radius: 10px;
  color: #e8f0fc;
  font-size: .9rem;
  outline: none;
  transition: border-color .2s;
}
.em-demo-input:focus { border-color: #3b82f6; }
.em-demo-input::placeholder { color: #5a6a7a; }
.em-demo-btn {
  padding: 13px 28px;
  background: #3b82f6;
  color: #fff;
  font-weight: 700;
  border-radius: 10px;
  text-decoration: none;
  font-size: .9rem;
  transition: background .2s;
  white-space: nowrap;
}
.em-demo-btn:hover { background: #2563eb; }
.em-cta-note { font-size: .75rem; color: #5a6a7a; margin-top: 16px; }
</style>
