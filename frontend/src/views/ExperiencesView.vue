<template>
  <div class="xp-root" ref="rootEl" @mousemove="onMouseMove">
    <!-- Film grain overlay -->
    <div class="xp-grain" aria-hidden="true"></div>

    <!-- Film strip -->
    <div class="xp-filmstrip" aria-hidden="true">
      <div class="xp-film-frame" v-for="f in filmFrames" :key="f.icon">
        <div class="xp-perf xp-perf-t"></div>
        <div class="xp-frame-content">{{ f.icon }}</div>
        <div class="xp-frame-label">{{ f.label }}</div>
        <div class="xp-perf xp-perf-b"></div>
      </div>
    </div>

    <!-- Hero -->
    <section class="xp-hero">
      <div class="container position-relative" style="z-index:2;">
        <div class="row align-items-center g-5">
          <div class="col-lg-6">
            <div class="xp-director-tag">
              <svg width="14" height="14" viewBox="0 0 14 14" fill="none" class="me-2">
                <rect x="1" y="3" width="12" height="8" rx="1.5" stroke="#f5a623" stroke-width="1.2"/>
                <path d="M4 3V2M7 3V1.5M10 3V2" stroke="#f5a623" stroke-width="1.2" stroke-linecap="round"/>
              </svg>
              {{ $t('experiences.hero.tag') }}
            </div>
            <h1 class="xp-h1">
              {{ $t('experiences.hero.h1') }}<br>
              <em class="xp-em">{{ $t('experiences.hero.h1em') }}</em>
            </h1>
            <p class="xp-desc">{{ $t('experiences.hero.desc') }}</p>
            <div class="d-flex gap-3 flex-wrap mt-5">
              <a href="#how-it-works" class="xp-btn-primary">{{ $t('experiences.hero.cta1') }}</a>
              <a href="#activities" class="xp-btn-ghost">{{ $t('experiences.hero.cta2') }}</a>
            </div>
            <div class="xp-counters">
              <div class="xp-counter">
                <span class="xp-cnt-v">{{ $t('experiences.hero.c1v') }}</span>
                <span class="xp-cnt-l">{{ $t('experiences.hero.c1l') }}</span>
              </div>
              <div class="xp-cdiv"></div>
              <div class="xp-counter">
                <span class="xp-cnt-v">{{ $t('experiences.hero.c2v') }}</span>
                <span class="xp-cnt-l">{{ $t('experiences.hero.c2l') }}</span>
              </div>
              <div class="xp-cdiv"></div>
              <div class="xp-counter">
                <span class="xp-cnt-v">{{ $t('experiences.hero.c3v') }}</span>
                <span class="xp-cnt-l">{{ $t('experiences.hero.c3l') }}</span>
              </div>
            </div>
          </div>
          <div class="col-lg-6 d-none d-lg-flex justify-content-center">
            <!-- Polaroid cards -->
            <div class="xp-polaroids" :style="parallaxStyle">
              <div class="xp-polaroid xp-p1">
                <div class="xp-polaroid-img">🏄</div>
                <div class="xp-polaroid-cap">Surf · Guanacaste</div>
              </div>
              <div class="xp-polaroid xp-p2">
                <div class="xp-polaroid-img">🪂</div>
                <div class="xp-polaroid-cap">Canopy · Monteverde</div>
              </div>
              <div class="xp-polaroid xp-p3">
                <div class="xp-polaroid-img">🚵</div>
                <div class="xp-polaroid-cap">MTB · Poás</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Activities -->
    <section class="xp-acts" id="activities">
      <div class="container">
        <div class="xp-eyebrow">{{ $t('experiences.acts.eyebrow') }}</div>
        <h2 class="xp-section-title">{{ $t('experiences.acts.title') }}</h2>
        <p class="xp-section-sub">{{ $t('experiences.acts.sub') }}</p>
        <div class="xp-acts-grid">
          <div class="xp-act-card" v-for="a in actKeys" :key="a.n">
            <div class="xp-act-tag">{{ $t(a.tag) }}</div>
            <div class="xp-act-icon">{{ a.icon }}</div>
            <h3 class="xp-act-name">{{ $t(a.n) }}</h3>
            <p class="xp-act-desc">{{ $t(a.d) }}</p>
          </div>
        </div>
      </div>
    </section>

    <!-- How it works -->
    <section class="xp-hiw" id="how-it-works">
      <div class="container">
        <div class="xp-eyebrow text-center">{{ $t('experiences.hiw.eyebrow') }}</div>
        <h2 class="xp-section-title text-center">{{ $t('experiences.hiw.title') }}</h2>
        <div class="xp-hiw-steps">
          <div class="xp-hiw-step">
            <div class="xp-hiw-num">01</div>
            <h3 class="xp-hiw-t">{{ $t('experiences.hiw.s1t') }}</h3>
            <p class="xp-hiw-d">{{ $t('experiences.hiw.s1d') }}</p>
          </div>
          <div class="xp-hiw-arrow">→</div>
          <div class="xp-hiw-step">
            <div class="xp-hiw-num">02</div>
            <h3 class="xp-hiw-t">{{ $t('experiences.hiw.s2t') }}</h3>
            <p class="xp-hiw-d">{{ $t('experiences.hiw.s2d') }}</p>
          </div>
          <div class="xp-hiw-arrow">→</div>
          <div class="xp-hiw-step">
            <div class="xp-hiw-num">03</div>
            <h3 class="xp-hiw-t">{{ $t('experiences.hiw.s3t') }}</h3>
            <p class="xp-hiw-d">{{ $t('experiences.hiw.s3d') }}</p>
          </div>
        </div>
      </div>
    </section>

    <!-- Gallery -->
    <section class="xp-gallery">
      <div class="container">
        <div class="xp-eyebrow text-center">{{ $t('experiences.gallery.eyebrow') }}</div>
        <h2 class="xp-section-title text-center mb-5">{{ $t('experiences.gallery.title') }}</h2>
        <div class="xp-gallery-grid">
          <div class="xp-gallery-item" v-for="g in galleryItems" :key="g.icon">
            <div class="xp-gallery-thumb">{{ g.icon }}</div>
            <div class="xp-gallery-label">{{ g.label }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- Impact stats -->
    <section class="xp-impact">
      <div class="container">
        <div class="xp-eyebrow text-center">{{ $t('experiences.impact.eyebrow') }}</div>
        <h2 class="xp-section-title text-center">{{ $t('experiences.impact.title') }}</h2>
        <p class="xp-section-sub text-center mb-5">{{ $t('experiences.impact.sub') }}</p>
        <div class="xp-impact-grid">
          <div class="xp-impact-cell">
            <div class="xp-impact-v">12.4K</div>
            <div class="xp-impact-l">{{ $t('experiences.impact.m1') }}</div>
          </div>
          <div class="xp-impact-cell">
            <div class="xp-impact-v">4.2×</div>
            <div class="xp-impact-l">{{ $t('experiences.impact.m2') }}</div>
          </div>
          <div class="xp-impact-cell">
            <div class="xp-impact-v">38%</div>
            <div class="xp-impact-l">{{ $t('experiences.impact.m3') }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- Testimonials -->
    <section class="xp-testi">
      <div class="container">
        <div class="xp-eyebrow text-center">{{ $t('experiences.testi.eyebrow') }}</div>
        <h2 class="xp-section-title text-center mb-5">{{ $t('experiences.testi.title') }}</h2>
        <div class="xp-testi-grid">
          <div class="xp-testi-card" v-for="t in testiKeys" :key="t.q">
            <p class="xp-testi-q">{{ $t(t.q) }}</p>
            <div class="xp-testi-author">
              <div class="xp-testi-av">{{ $t(t.n).charAt(0) }}</div>
              <div>
                <div class="xp-testi-name">{{ $t(t.n) }}</div>
                <div class="xp-testi-role">{{ $t(t.r) }}</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- CTA -->
    <section class="xp-cta">
      <div class="container text-center">
        <h2 class="xp-cta-title">
          {{ $t('experiences.cta.title') }}<br>
          <em class="xp-em">{{ $t('experiences.cta.titleem') }}</em>
        </h2>
        <p class="xp-cta-sub">{{ $t('experiences.cta.sub') }}</p>
        <div class="d-flex justify-content-center gap-3 flex-wrap">
          <RouterLink to="/register" class="xp-btn-primary">{{ $t('experiences.cta.cta1') }}</RouterLink>
          <RouterLink to="/videos" class="xp-btn-ghost">{{ $t('experiences.cta.cta2') }}</RouterLink>
        </div>
      </div>
    </section>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useProductStore } from '@/stores/product'

const productStore = useProductStore()
onMounted(() => productStore.setProduct('experiences'))

const rootEl = ref(null)
const mouse = ref({ x: 0, y: 0 })

function onMouseMove(e) {
  const el = rootEl.value
  if (!el) return
  const r = el.getBoundingClientRect()
  mouse.value = {
    x: (e.clientX - r.left - r.width / 2) / r.width,
    y: (e.clientY - r.top - r.height / 2) / r.height,
  }
}

const parallaxStyle = computed(() => ({
  transform: `translate(${mouse.value.x * 18}px, ${mouse.value.y * 12}px)`,
  transition: 'transform .15s ease-out',
}))

const filmFrames = [
  { icon: '🏄', label: 'Surf' },
  { icon: '🪂', label: 'Canopy' },
  { icon: '🚵', label: 'MTB' },
  { icon: '🤿', label: 'Snorkel' },
]

const actKeys = [
  { icon: '🌊', tag: 'experiences.acts.a1t', n: 'experiences.acts.a1n', d: 'experiences.acts.a1d' },
  { icon: '⚡', tag: 'experiences.acts.a2t', n: 'experiences.acts.a2n', d: 'experiences.acts.a2d' },
  { icon: '🌿', tag: 'experiences.acts.a3t', n: 'experiences.acts.a3n', d: 'experiences.acts.a3d' },
  { icon: '👥', tag: 'experiences.acts.a4t', n: 'experiences.acts.a4n', d: 'experiences.acts.a4d' },
]

const galleryItems = [
  { icon: '🏄', label: 'Surf en Guanacaste' },
  { icon: '🪂', label: 'Canopy Monteverde' },
  { icon: '🤿', label: 'Snorkel Isla del Coco' },
  { icon: '🚵', label: 'MTB Poás' },
  { icon: '🛶', label: 'Rafting Río Pacuare' },
  { icon: '🧗', label: 'Escalada Chirripó' },
]

const testiKeys = [
  { q: 'experiences.testi.t1q', n: 'experiences.testi.t1n', r: 'experiences.testi.t1r' },
  { q: 'experiences.testi.t2q', n: 'experiences.testi.t2n', r: 'experiences.testi.t2r' },
  { q: 'experiences.testi.t3q', n: 'experiences.testi.t3n', r: 'experiences.testi.t3r' },
]
</script>

<style scoped>
.xp-root {
  min-height: 100vh;
  background: #0d0a06;
  color: #e8ddd0;
  position: relative;
  overflow-x: hidden;
}

/* Film grain */
.xp-grain {
  position: fixed;
  inset: 0;
  pointer-events: none;
  z-index: 1;
  opacity: .025;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='200' height='200'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='.9' numOctaves='4' stitchTiles='stitch'/%3E%3C/filter%3E%3Crect width='200' height='200' filter='url(%23n)' opacity='1'/%3E%3C/svg%3E");
  background-repeat: repeat;
}

/* Film strip */
.xp-filmstrip {
  position: fixed;
  right: 0; top: 0; bottom: 0;
  width: 80px;
  background: #1a1208;
  border-left: 2px solid #2a1f0f;
  z-index: 0;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  gap: 0;
}
.xp-film-frame {
  height: 25vh;
  min-height: 120px;
  position: relative;
  border-bottom: 2px solid #2a1f0f;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 4px;
}
.xp-perf {
  position: absolute;
  left: 50%; transform: translateX(-50%);
  width: 18px; height: 12px;
  background: #0d0a06;
  border: 1.5px solid #3a2f1f;
  border-radius: 2px;
}
.xp-perf-t { top: 4px; }
.xp-perf-b { bottom: 4px; }
.xp-frame-content { font-size: 1.6rem; }
.xp-frame-label { font-size: .5rem; color: #6a5535; text-transform: uppercase; letter-spacing: .08em; }

/* Hero */
.xp-hero {
  padding: 100px 0 60px;
  position: relative; z-index: 2;
  padding-right: 90px;
}

.xp-director-tag {
  display: inline-flex;
  align-items: center;
  font-size: .72rem;
  letter-spacing: .12em;
  text-transform: uppercase;
  color: #f5a623;
  background: rgba(245,166,35,.07);
  border: 1px solid rgba(245,166,35,.2);
  padding: 6px 14px;
  border-radius: 6px;
  font-weight: 700;
  margin-bottom: 20px;
}
.xp-h1 {
  font-size: clamp(2.4rem, 5.5vw, 4rem);
  font-weight: 800;
  color: #f5e8d0;
  line-height: 1.1;
  margin-bottom: 1.2rem;
}
.xp-em { font-style: italic; color: #f5a623; }
.xp-desc { font-size: .98rem; color: #9a8060; line-height: 1.7; max-width: 500px; }

.xp-btn-primary {
  display: inline-block;
  padding: 14px 32px;
  background: #f5a623;
  color: #000;
  font-weight: 700;
  border-radius: 6px;
  text-decoration: none;
  transition: transform .2s, box-shadow .2s;
  font-size: .95rem;
}
.xp-btn-primary:hover { transform: translateY(-2px); box-shadow: 0 10px 30px rgba(245,166,35,.4); }
.xp-btn-ghost {
  display: inline-block;
  padding: 14px 32px;
  border: 1.5px solid rgba(245,166,35,.35);
  color: #f5a623;
  font-weight: 600;
  border-radius: 6px;
  text-decoration: none;
  transition: background .2s;
  font-size: .95rem;
}
.xp-btn-ghost:hover { background: rgba(245,166,35,.08); }

.xp-counters {
  display: flex;
  align-items: center;
  gap: 20px;
  margin-top: 36px;
}
.xp-counter { text-align: center; }
.xp-cnt-v { display: block; font-size: 1.8rem; font-weight: 800; color: #f5a623; font-variant-numeric: tabular-nums; }
.xp-cnt-l { font-size: .72rem; color: #7a6040; }
.xp-cdiv { width: 1px; height: 36px; background: rgba(245,166,35,.2); }

/* Polaroids */
.xp-polaroids { position: relative; width: 340px; height: 340px; }
.xp-polaroid {
  position: absolute;
  width: 160px;
  background: #f5e8d0;
  padding: 10px 10px 28px;
  box-shadow: 0 12px 40px rgba(0,0,0,.4);
  transition: transform .3s;
}
.xp-polaroid:hover { z-index: 10; }
.xp-polaroid-img {
  width: 100%;
  height: 120px;
  background: #e8d5b5;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 3rem;
}
.xp-polaroid-cap { font-size: .7rem; color: #6a5535; text-align: center; margin-top: 8px; font-family: 'Courier New', monospace; }
.xp-p1 { top: 0; left: 30px; transform: rotate(-4deg); }
.xp-p2 { top: 60px; left: 130px; transform: rotate(3deg); }
.xp-p3 { top: 130px; left: 60px; transform: rotate(-1.5deg); }

/* Activities */
.xp-acts {
  padding: 80px 0;
  position: relative; z-index: 2;
  padding-right: 90px;
}
.xp-eyebrow {
  font-size: .72rem;
  letter-spacing: .14em;
  text-transform: uppercase;
  color: #f5a623;
  font-weight: 700;
  margin-bottom: 12px;
}
.xp-section-title { font-size: clamp(1.6rem, 4vw, 2.2rem); font-weight: 700; color: #f5e8d0; margin-bottom: 12px; }
.xp-section-sub { color: #7a6040; font-size: .9rem; margin-bottom: 36px; }

.xp-acts-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 20px;
  margin-top: 40px;
}
.xp-act-card {
  background: rgba(245,166,35,.04);
  border: 1px solid rgba(245,166,35,.12);
  border-radius: 16px;
  padding: 28px 24px;
  transition: transform .2s, border-color .2s;
}
.xp-act-card:hover { transform: translateY(-5px) scale(1.02); border-color: rgba(245,166,35,.3); }
.xp-act-tag {
  font-size: .62rem;
  letter-spacing: .1em;
  text-transform: uppercase;
  color: #f5a623;
  background: rgba(245,166,35,.1);
  padding: 3px 10px;
  border-radius: 50px;
  display: inline-block;
  margin-bottom: 14px;
}
.xp-act-icon { font-size: 2.4rem; margin-bottom: 14px; }
.xp-act-name { font-size: 1rem; font-weight: 700; color: #f5e8d0; margin-bottom: 8px; }
.xp-act-desc { font-size: .85rem; color: #7a6040; line-height: 1.6; }

/* How it works */
.xp-hiw {
  padding: 80px 0;
  position: relative; z-index: 2;
  padding-right: 90px;
  background: rgba(245,166,35,.025);
  border-top: 1px solid rgba(245,166,35,.07);
  border-bottom: 1px solid rgba(245,166,35,.07);
}
.xp-hiw-steps {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 16px;
  margin-top: 48px;
}
.xp-hiw-step {
  background: rgba(245,166,35,.05);
  border: 1px solid rgba(245,166,35,.15);
  border-radius: 16px;
  padding: 32px 28px;
  max-width: 260px;
  text-align: center;
}
.xp-hiw-num { font-size: 2.5rem; font-weight: 900; color: rgba(245,166,35,.2); line-height: 1; margin-bottom: 12px; }
.xp-hiw-t { font-size: 1rem; font-weight: 700; color: #f5e8d0; margin-bottom: 8px; }
.xp-hiw-d { font-size: .85rem; color: #7a6040; }
.xp-hiw-arrow { font-size: 1.5rem; color: rgba(245,166,35,.3); flex-shrink: 0; }

/* Gallery */
.xp-gallery {
  padding: 80px 0;
  position: relative; z-index: 2;
  padding-right: 90px;
}
.xp-gallery-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(160px, 1fr));
  gap: 16px;
}
.xp-gallery-item {
  border-radius: 12px;
  overflow: hidden;
  background: #1a1208;
  border: 1px solid rgba(245,166,35,.1);
  padding: 10px;
  transition: transform .2s;
  text-align: center;
}
.xp-gallery-item:hover { transform: scale(1.04); border-color: rgba(245,166,35,.3); }
.xp-gallery-thumb {
  font-size: 3.5rem;
  padding: 16px 0 8px;
  background: rgba(245,166,35,.05);
  border-radius: 8px;
  margin-bottom: 8px;
}
.xp-gallery-label { font-size: .72rem; color: #7a6040; }

/* Impact */
.xp-impact {
  padding: 80px 0;
  position: relative; z-index: 2;
  padding-right: 90px;
}
.xp-impact-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 20px;
}
.xp-impact-cell {
  text-align: center;
  padding: 36px 20px;
  background: rgba(245,166,35,.05);
  border: 1px solid rgba(245,166,35,.12);
  border-radius: 16px;
}
.xp-impact-v { font-size: 2.8rem; font-weight: 800; color: #f5a623; font-variant-numeric: tabular-nums; }
.xp-impact-l { font-size: .82rem; color: #7a6040; margin-top: 8px; }

/* Testimonials */
.xp-testi {
  padding: 80px 0;
  position: relative; z-index: 2;
  padding-right: 90px;
  background: rgba(245,166,35,.02);
}
.xp-testi-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 20px;
}
.xp-testi-card {
  background: rgba(255,255,255,.02);
  border: 1px solid rgba(245,166,35,.1);
  border-radius: 16px;
  padding: 28px;
}
.xp-testi-q { font-size: .9rem; color: #c0a878; line-height: 1.7; font-style: italic; margin-bottom: 20px; }
.xp-testi-author { display: flex; align-items: center; gap: 12px; }
.xp-testi-av {
  width: 38px; height: 38px;
  border-radius: 50%;
  background: rgba(245,166,35,.15);
  border: 1.5px solid rgba(245,166,35,.35);
  display: flex; align-items: center; justify-content: center;
  color: #f5a623;
  font-weight: 700;
  font-size: .9rem;
  flex-shrink: 0;
}
.xp-testi-name { font-size: .88rem; font-weight: 700; color: #f5e8d0; }
.xp-testi-role { font-size: .75rem; color: #7a6040; }

/* CTA */
.xp-cta {
  padding: 100px 0 120px;
  position: relative; z-index: 2;
  padding-right: 90px;
}
.xp-cta-title { font-size: clamp(1.8rem, 4vw, 2.8rem); font-weight: 800; color: #f5e8d0; margin-bottom: 16px; }
.xp-cta-sub { color: #7a6040; font-size: .95rem; margin-bottom: 36px; }

@media (max-width: 768px) {
  .xp-filmstrip { display: none; }
  .xp-hero, .xp-acts, .xp-hiw, .xp-gallery, .xp-impact, .xp-testi, .xp-cta { padding-right: 0; }
}
</style>
