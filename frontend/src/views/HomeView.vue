<template>
  <div class="home-root">
    <canvas ref="canvasEl" class="home-canvas"></canvas>

    <!-- Hero -->
    <section class="hm-hero">
      <div class="container position-relative" style="z-index:2;">
        <div class="hm-eyebrow mb-3">VidexCR · Plataforma de video</div>
        <h1 class="hm-h1">
          {{ $t('main.hero.h1') }}<br>
          <span class="hm-h1-b">{{ $t('main.hero.h1b') }}</span>
        </h1>
        <p class="hm-sub">{{ $t('main.hero.sub') }}</p>
        <p class="hm-desc">{{ $t('main.hero.desc') }}</p>
      </div>
    </section>

    <!-- Product cards -->
    <section class="hm-products">
      <div class="container">
        <div class="hm-cards">
          <!-- Sports -->
          <div class="hm-card hm-card--sports" @mouseenter="hoverCard='sports'" @mouseleave="hoverCard=''">
            <div class="hm-card-glow"></div>
            <div class="hm-card-tag">{{ $t('main.products.sports.tag') }}</div>
            <div class="hm-card-icon">
              <svg width="48" height="48" viewBox="0 0 48 48" fill="none">
                <circle cx="24" cy="24" r="22" stroke="#00e676" stroke-width="2" fill="none" opacity=".3"/>
                <circle cx="24" cy="24" r="14" stroke="#00e676" stroke-width="1.5" fill="none"/>
                <circle cx="24" cy="24" r="3" fill="#00e676"/>
                <line x1="24" y1="2" x2="24" y2="46" stroke="#00e676" stroke-width="1" opacity=".4"/>
                <line x1="2" y1="24" x2="46" y2="24" stroke="#00e676" stroke-width="1" opacity=".4"/>
              </svg>
            </div>
            <h2 class="hm-card-name">{{ $t('main.products.sports.name') }}</h2>
            <p class="hm-card-desc">{{ $t('main.products.sports.desc') }}</p>
            <RouterLink to="/sports" class="hm-card-cta hm-card-cta--sports">
              {{ $t('main.products.sports.cta') }} →
            </RouterLink>
          </div>

          <!-- Empresas -->
          <div class="hm-card hm-card--empresas" @mouseenter="hoverCard='empresas'" @mouseleave="hoverCard=''">
            <div class="hm-card-glow"></div>
            <div class="hm-card-tag">{{ $t('main.products.empresas.tag') }}</div>
            <div class="hm-card-icon">
              <svg width="48" height="48" viewBox="0 0 48 48" fill="none">
                <path d="M24 4L8 12v12c0 9.5 6.8 18.4 16 21 9.2-2.6 16-11.5 16-21V12L24 4z" stroke="#3b82f6" stroke-width="2" fill="none" opacity=".4"/>
                <path d="M24 10L12 17v9c0 6.6 4.8 12.8 12 14.7 7.2-1.9 12-8.1 12-14.7v-9L24 10z" stroke="#3b82f6" stroke-width="1.5" fill="none"/>
                <path d="M19 24l3 3 7-7" stroke="#3b82f6" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
            </div>
            <h2 class="hm-card-name">{{ $t('main.products.empresas.name') }}</h2>
            <p class="hm-card-desc">{{ $t('main.products.empresas.desc') }}</p>
            <RouterLink to="/empresas" class="hm-card-cta hm-card-cta--empresas">
              {{ $t('main.products.empresas.cta') }} →
            </RouterLink>
          </div>

          <!-- Experiences -->
          <div class="hm-card hm-card--exp" @mouseenter="hoverCard='exp'" @mouseleave="hoverCard=''">
            <div class="hm-card-glow"></div>
            <div class="hm-card-tag">{{ $t('main.products.experiences.tag') }}</div>
            <div class="hm-card-icon">
              <svg width="48" height="48" viewBox="0 0 48 48" fill="none">
                <rect x="6" y="12" width="36" height="24" rx="3" stroke="#f5a623" stroke-width="2" fill="none" opacity=".4"/>
                <circle cx="24" cy="24" r="6" stroke="#f5a623" stroke-width="1.5" fill="none"/>
                <circle cx="24" cy="24" r="2.5" fill="#f5a623"/>
                <rect x="18" y="8" width="12" height="4" rx="1" stroke="#f5a623" stroke-width="1.5" fill="none"/>
                <circle cx="38" cy="17" r="2" fill="#f5a623" opacity=".6"/>
              </svg>
            </div>
            <h2 class="hm-card-name">{{ $t('main.products.experiences.name') }}</h2>
            <p class="hm-card-desc">{{ $t('main.products.experiences.desc') }}</p>
            <RouterLink to="/experiences" class="hm-card-cta hm-card-cta--exp">
              {{ $t('main.products.experiences.cta') }} →
            </RouterLink>
          </div>
        </div>
      </div>
    </section>

    <!-- Platform features -->
    <section class="hm-platform">
      <div class="container">
        <div class="hm-section-eyebrow">{{ $t('main.platform.eyebrow') }}</div>
        <h2 class="hm-section-title">{{ $t('main.platform.title') }}</h2>
        <p class="hm-section-sub">{{ $t('main.platform.sub') }}</p>
        <div class="hm-features">
          <div class="hm-feat">
            <div class="hm-feat-icon">☁</div>
            <div class="hm-feat-t">{{ $t('main.platform.f1t') }}</div>
            <div class="hm-feat-d">{{ $t('main.platform.f1d') }}</div>
          </div>
          <div class="hm-feat">
            <div class="hm-feat-icon">🎥</div>
            <div class="hm-feat-t">{{ $t('main.platform.f2t') }}</div>
            <div class="hm-feat-d">{{ $t('main.platform.f2d') }}</div>
          </div>
          <div class="hm-feat">
            <div class="hm-feat-icon">🔗</div>
            <div class="hm-feat-t">{{ $t('main.platform.f3t') }}</div>
            <div class="hm-feat-d">{{ $t('main.platform.f3d') }}</div>
          </div>
          <div class="hm-feat">
            <div class="hm-feat-icon">⚡</div>
            <div class="hm-feat-t">{{ $t('main.platform.f4t') }}</div>
            <div class="hm-feat-d">{{ $t('main.platform.f4d') }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- Partners -->
    <section class="hm-partners">
      <div class="container text-center">
        <div class="hm-section-eyebrow">{{ $t('main.partners.eyebrow') }}</div>
        <h2 class="hm-section-title">{{ $t('main.partners.title') }}</h2>
        <p class="hm-section-sub mb-5">{{ $t('main.partners.sub') }}</p>
        <div class="hm-partner-logo">
          <a href="https://ocsolutionscr.com/" target="_blank" rel="noopener noreferrer">
            <img :src="ocLogo" alt="OC Solutions" class="hm-oc-img" />
          </a>
        </div>
        <div class="hm-partner-socials">
          <a href="https://www.facebook.com/share/1CoWs5zm75/?mibextid=wwXIfr" target="_blank" rel="noopener noreferrer" class="hm-partner-social-link">
            <i class="bi bi-facebook"></i>
          </a>
          <a href="https://www.instagram.com/oc.solutions.cr?igsh=MW9qMDUxN20xbjNhaQ==" target="_blank" rel="noopener noreferrer" class="hm-partner-social-link">
            <i class="bi bi-instagram"></i>
          </a>
        </div>
      </div>
    </section>

    <!-- CTA -->
    <section class="hm-cta">
      <div class="container text-center">
        <h2 class="hm-cta-title">{{ $t('main.cta.title') }}</h2>
        <p class="hm-cta-sub">{{ $t('main.cta.sub') }}</p>
        <RouterLink to="/register" class="hm-cta-btn">{{ $t('main.cta.btn') }}</RouterLink>
      </div>
    </section>
  </div>
</template>

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'

const canvasEl = ref(null)
const hoverCard = ref('')
const ocLogo = '/oc-solutions-logo.png'

let raf = null

onMounted(() => {
  const canvas = canvasEl.value
  if (!canvas) return
  const ctx = canvas.getContext('2d')

  const colors = ['#00e676', '#3b82f6', '#f5a623']
  const particles = []

  function resize() {
    canvas.width = canvas.offsetWidth
    canvas.height = canvas.offsetHeight
  }

  function init() {
    particles.length = 0
    for (let i = 0; i < 90; i++) {
      const c = colors[Math.floor(Math.random() * colors.length)]
      particles.push({
        x: Math.random() * canvas.width,
        y: Math.random() * canvas.height,
        r: Math.random() * 2 + 0.5,
        vx: (Math.random() - 0.5) * 0.4,
        vy: (Math.random() - 0.5) * 0.4,
        color: c,
        alpha: Math.random() * 0.5 + 0.15,
      })
    }
  }

  function draw() {
    ctx.clearRect(0, 0, canvas.width, canvas.height)
    for (const p of particles) {
      p.x += p.vx
      p.y += p.vy
      if (p.x < 0) p.x = canvas.width
      if (p.x > canvas.width) p.x = 0
      if (p.y < 0) p.y = canvas.height
      if (p.y > canvas.height) p.y = 0
      ctx.beginPath()
      ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2)
      ctx.fillStyle = p.color
      ctx.globalAlpha = p.alpha
      ctx.fill()
    }
    ctx.globalAlpha = 1
    raf = requestAnimationFrame(draw)
  }

  const ro = new ResizeObserver(() => { resize(); init() })
  ro.observe(canvas.parentElement || canvas)
  resize()
  init()
  draw()

  onUnmounted(() => {
    cancelAnimationFrame(raf)
    ro.disconnect()
  })
})
</script>

<style scoped>
.home-root {
  min-height: 100vh;
  background: #08080f;
  color: #e8e8f0;
  position: relative;
  overflow-x: hidden;
}
.home-canvas {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  z-index: 0;
  opacity: .6;
}

/* Hero */
.hm-hero {
  padding: 120px 0 60px;
  position: relative;
  z-index: 1;
  text-align: center;
}
.hm-eyebrow {
  font-size: .75rem;
  letter-spacing: .15em;
  text-transform: uppercase;
  color: var(--gold, #f0a500);
  font-weight: 600;
}
.hm-h1 {
  font-size: clamp(2.8rem, 7vw, 5rem);
  font-weight: 800;
  line-height: 1.1;
  color: #fff;
  margin-bottom: 1rem;
}
.hm-h1-b { color: var(--gold, #f0a500); }
.hm-sub {
  font-size: clamp(1.1rem, 2.5vw, 1.5rem);
  color: #c0c0d0;
  margin-bottom: .5rem;
}
.hm-desc { color: #888; font-size: .95rem; }

/* Product cards */
.hm-products { padding: 40px 0 80px; position: relative; z-index: 1; }
.hm-cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 24px;
}
.hm-card {
  position: relative;
  border-radius: 20px;
  padding: 36px 32px 32px;
  background: rgba(255,255,255,.03);
  border: 1px solid rgba(255,255,255,.07);
  transition: transform .25s, border-color .25s;
  overflow: hidden;
}
.hm-card:hover { transform: translateY(-6px); }
.hm-card--sports:hover { border-color: rgba(0,230,118,.35); }
.hm-card--empresas:hover { border-color: rgba(59,130,246,.35); }
.hm-card--exp:hover { border-color: rgba(245,166,35,.35); }

.hm-card-glow {
  position: absolute;
  top: -60px; left: -60px;
  width: 200px; height: 200px;
  border-radius: 50%;
  filter: blur(60px);
  opacity: 0;
  transition: opacity .4s;
  pointer-events: none;
}
.hm-card--sports .hm-card-glow { background: #00e676; }
.hm-card--empresas .hm-card-glow { background: #3b82f6; }
.hm-card--exp .hm-card-glow { background: #f5a623; }
.hm-card:hover .hm-card-glow { opacity: .12; }

.hm-card-tag {
  font-size: .68rem;
  letter-spacing: .12em;
  text-transform: uppercase;
  font-weight: 700;
  margin-bottom: 20px;
}
.hm-card--sports .hm-card-tag { color: #00e676; }
.hm-card--empresas .hm-card-tag { color: #3b82f6; }
.hm-card--exp .hm-card-tag { color: #f5a623; }

.hm-card-icon { margin-bottom: 20px; }
.hm-card-name { font-size: 1.4rem; font-weight: 700; color: #fff; margin-bottom: 12px; }
.hm-card-desc { font-size: .9rem; color: #aaa; line-height: 1.6; margin-bottom: 28px; }

.hm-card-cta {
  display: inline-block;
  padding: 10px 24px;
  border-radius: 50px;
  font-size: .85rem;
  font-weight: 600;
  text-decoration: none;
  border: 1.5px solid;
  transition: background .2s, color .2s;
}
.hm-card-cta--sports { color: #00e676; border-color: #00e676; }
.hm-card-cta--sports:hover { background: #00e676; color: #000; }
.hm-card-cta--empresas { color: #3b82f6; border-color: #3b82f6; }
.hm-card-cta--empresas:hover { background: #3b82f6; color: #fff; }
.hm-card-cta--exp { color: #f5a623; border-color: #f5a623; }
.hm-card-cta--exp:hover { background: #f5a623; color: #000; }

/* Platform */
.hm-platform {
  padding: 80px 0;
  background: rgba(255,255,255,.015);
  position: relative; z-index: 1;
  text-align: center;
}
.hm-section-eyebrow {
  font-size: .72rem;
  letter-spacing: .15em;
  text-transform: uppercase;
  color: var(--gold, #f0a500);
  font-weight: 700;
  margin-bottom: 12px;
}
.hm-section-title { font-size: clamp(1.6rem, 4vw, 2.4rem); font-weight: 700; color: #fff; margin-bottom: 12px; }
.hm-section-sub { color: #888; font-size: .95rem; margin-bottom: 48px; }

.hm-features {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 24px;
  margin-top: 48px;
}
.hm-feat {
  background: rgba(255,255,255,.04);
  border: 1px solid rgba(255,255,255,.06);
  border-radius: 16px;
  padding: 28px 20px;
  text-align: center;
}
.hm-feat-icon { font-size: 2rem; margin-bottom: 14px; }
.hm-feat-t { font-size: .95rem; font-weight: 700; color: #e0e0f0; margin-bottom: 8px; }
.hm-feat-d { font-size: .82rem; color: #888; }

/* Partners */
.hm-partners { padding: 80px 0; position: relative; z-index: 1; }
.hm-partner-logo { display: flex; justify-content: center; }
.hm-oc-img { max-height: 120px; opacity: .9; filter: brightness(1.1); }
.hm-partner-socials { display: flex; justify-content: center; gap: 12px; margin-top: 16px; }
.hm-partner-social-link { color: var(--muted); font-size: 1.1rem; text-decoration: none; transition: color .2s; }
.hm-partner-social-link:hover { color: var(--gold); }

/* CTA */
.hm-cta {
  padding: 100px 0 120px;
  position: relative; z-index: 1;
}
.hm-cta-title { font-size: clamp(1.8rem, 4vw, 2.8rem); font-weight: 800; color: #fff; margin-bottom: 16px; }
.hm-cta-sub { color: #888; font-size: .95rem; margin-bottom: 36px; }
.hm-cta-btn {
  display: inline-block;
  padding: 16px 44px;
  background: linear-gradient(135deg, var(--gold, #f0a500), #e08800);
  color: #000;
  font-weight: 700;
  font-size: 1rem;
  border-radius: 50px;
  text-decoration: none;
  transition: transform .2s, box-shadow .2s;
}
.hm-cta-btn:hover { transform: translateY(-2px); box-shadow: 0 12px 32px rgba(240,165,0,.35); }
</style>
