<template>
  <div class="gif-picker" @click.stop>
    <div class="mb-2 d-flex gap-2">
      <input v-model="query" class="form-control form-control-sm" placeholder="Search GIFs..."
        @keyup.enter="search" @input="onInput" />
      <button class="btn btn-sm btn-videx-primary px-3" @click="search" :disabled="loading">
        <span v-if="loading" class="spinner-border spinner-border-sm"></span>
        <i v-else class="bi bi-search"></i>
      </button>
    </div>
    <div class="gif-grid" v-if="gifs.length">
      <img v-for="gif in gifs" :key="gif.id"
        :src="gif.media_formats?.tinygif?.url || gif.media_formats?.gif?.url"
        class="gif-item" @click="$emit('select', gif.media_formats?.gif?.url || gif.media_formats?.tinygif?.url)"
        :alt="gif.title" loading="lazy" />
    </div>
    <div v-else-if="!loading" class="text-center py-3 text-muted small">
      {{ query ? 'No GIFs found' : 'Type to search GIFs' }}
    </div>
    <div v-if="loading" class="text-center py-3">
      <div class="spinner-border spinner-border-sm" style="color:var(--gold);"></div>
    </div>
    <p class="text-muted mt-1 mb-0" style="font-size:.65rem;text-align:right;">Powered by Tenor</p>
  </div>
</template>

<script setup>
import { ref } from 'vue'

defineEmits(['select'])

const query = ref('')
const gifs = ref([])
const loading = ref(false)
let debounceTimer = null

const TENOR_KEY = 'AIzaSyAyimkuYQYF_y7VMHe1iX-BiPwi7NNl-Ns' // Tenor demo key

async function search() {
  if (!query.value.trim()) return
  loading.value = true
  try {
    const res = await fetch(
      `https://tenor.googleapis.com/v2/search?q=${encodeURIComponent(query.value)}&key=${TENOR_KEY}&limit=20&media_filter=tinygif,gif`
    )
    const data = await res.json()
    gifs.value = data.results || []
  } catch {
    gifs.value = []
  } finally {
    loading.value = false
  }
}

async function loadTrending() {
  loading.value = true
  try {
    const res = await fetch(
      `https://tenor.googleapis.com/v2/featured?key=${TENOR_KEY}&limit=20&media_filter=tinygif,gif`
    )
    const data = await res.json()
    gifs.value = data.results || []
  } catch {
    gifs.value = []
  } finally {
    loading.value = false
  }
}

function onInput() {
  clearTimeout(debounceTimer)
  if (!query.value.trim()) { gifs.value = []; return }
  debounceTimer = setTimeout(search, 500)
}

// Load trending on mount
loadTrending()
</script>

<style scoped>
.gif-picker {
  background: var(--bg2, #1e1e2e);
  border: 1px solid var(--border, rgba(255,255,255,.1));
  border-radius: 12px;
  padding: 12px;
  width: 320px;
  max-height: 350px;
  display: flex;
  flex-direction: column;
  box-shadow: 0 8px 32px rgba(0,0,0,.4);
}
.gif-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 4px;
  overflow-y: auto;
  flex: 1;
}
.gif-item {
  width: 100%;
  aspect-ratio: 1;
  object-fit: cover;
  border-radius: 6px;
  cursor: pointer;
  border: 2px solid transparent;
  transition: border-color .15s, transform .15s;
}
.gif-item:hover {
  border-color: var(--gold, #f0a500);
  transform: scale(1.03);
}
</style>
