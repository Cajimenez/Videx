<template>
  <div class="nf-wrapper">
    <div class="nf-card">
      <div class="nf-code">{{ $t('notFound.code') }}</div>
      <div class="nf-glitch" aria-hidden="true">404</div>
      <h1 class="nf-title">{{ $t('notFound.title') }}</h1>
      <p class="nf-desc">{{ $t('notFound.desc') }}</p>
      <div class="d-flex gap-3 justify-content-center flex-wrap mt-4">
        <RouterLink to="/" class="btn btn-videx-primary px-4">
          <i class="bi bi-house-fill me-2"></i>{{ $t('notFound.home') }}
        </RouterLink>
        <button class="btn nf-back-btn px-4" @click="$router.back()">
          <i class="bi bi-arrow-left me-2"></i>{{ $t('notFound.back') }}
        </button>
      </div>
    </div>
  </div>
</template>

<script setup>
</script>

<style scoped>
.nf-wrapper {
  min-height: 80vh;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 2rem;
}

.nf-card {
  text-align: center;
  max-width: 480px;
  position: relative;
}

.nf-code {
  font-size: clamp(6rem, 20vw, 9rem);
  font-weight: 900;
  line-height: 1;
  background: var(--videx-gradient, linear-gradient(135deg, var(--gold) 0%, var(--purple) 100%));
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  background-clip: text;
  user-select: none;
}

/* Glitch ghost behind the number */
.nf-glitch {
  position: absolute;
  top: 0; left: 50%;
  transform: translateX(-50%);
  font-size: clamp(6rem, 20vw, 9rem);
  font-weight: 900;
  line-height: 1;
  color: var(--purple, #7c3aed);
  opacity: 0.08;
  pointer-events: none;
  animation: glitch 4s infinite;
}

@keyframes glitch {
  0%, 90%, 100% { transform: translateX(-50%) skewX(0deg); opacity: 0.08; }
  92%           { transform: translateX(calc(-50% + 4px)) skewX(-4deg); opacity: 0.12; }
  94%           { transform: translateX(calc(-50% - 4px)) skewX(4deg); opacity: 0.12; }
  96%           { transform: translateX(-50%) skewX(0deg); opacity: 0.08; }
}

.nf-title {
  font-size: 1.5rem;
  font-weight: 700;
  color: #fff;
  margin-top: 1rem;
  margin-bottom: 0.5rem;
}

.nf-desc {
  color: var(--muted, #6b7280);
  font-size: 0.95rem;
}

.nf-back-btn {
  background: var(--bg3, rgba(255,255,255,0.05));
  border: 1px solid var(--border2, rgba(255,255,255,0.1));
  color: var(--muted, #9ca3af);
  transition: all .2s;
}
.nf-back-btn:hover {
  background: var(--bg4, rgba(255,255,255,0.08));
  color: #fff;
}
</style>
