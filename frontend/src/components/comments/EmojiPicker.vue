<template>
  <div class="emoji-picker" @click.stop>
    <div class="emoji-search mb-2">
      <input v-model="search" class="form-control form-control-sm" placeholder="Search emoji..." />
    </div>
    <div class="emoji-categories">
      <button v-for="cat in categories" :key="cat.name"
        class="emoji-cat-btn"
        :class="{ active: activeCategory === cat.name }"
        @click="activeCategory = cat.name"
        :title="cat.name">
        {{ cat.icon }}
      </button>
    </div>
    <div class="emoji-grid">
      <button v-for="emoji in filteredEmojis" :key="emoji"
        class="emoji-btn" @click="$emit('select', emoji)" :title="emoji">
        {{ emoji }}
      </button>
    </div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'

defineEmits(['select'])

const search = ref('')
const activeCategory = ref('Smileys')

const categories = [
  { name: 'Smileys', icon: '😀', emojis: ['😀','😁','😂','🤣','😃','😄','😅','😆','😉','😊','😋','😎','😍','🥰','😘','🤩','😏','😒','😞','😔','😟','😕','🙁','☹️','😣','😖','😫','😩','🥺','😢','😭','😤','😠','😡','🤬','🤯','😳','🥵','🥶','😱','😨','😰','😥','😓','🤗','🤔','🤭','🤫','🤥','😶','😐','😑','😬','🙄','😯','😦','😧','😮','😲','🥱','😴','🤤','😪','😵','🤐','🥴','🤢','🤮','🤧','😷','🤒','🤕','💀','☠️'] },
  { name: 'Gestures', icon: '👋', emojis: ['👋','🤚','🖐️','✋','🖖','👌','🤌','✌️','🤞','🤟','🤘','🤙','👈','👉','👆','🖕','👇','☝️','👍','👎','✊','👊','🤛','🤜','👏','🙌','👐','🤲','🤝','🙏','✍️','💅','🤳','💪','🦵','🦶','👂','👃','👀','👁️','👅','👄'] },
  { name: 'Hearts', icon: '❤️', emojis: ['❤️','🧡','💛','💚','💙','💜','🖤','🤍','🤎','💔','❣️','💕','💞','💓','💗','💖','💘','💝','💟','☮️','✝️','☯️','🔥','💥','✨','⭐','🌟','💫','💢','💬','💭','💯','‼️','⁉️','❓','❔','❕','❗'] },
  { name: 'Sports', icon: '⚽', emojis: ['⚽','🏀','🏈','⚾','🥎','🎾','🏐','🏉','🥏','🎱','🏓','🏸','🏒','🥍','🏑','🏏','🎿','🛷','🥌','🎯','🪀','🪁','🎣','🤿','🎽','🎰','🎲','🎮','🕹️','🎭','🎨','🖼️','🎪','🤹','🎠','🎡','🎢','🎪'] },
  { name: 'Food', icon: '🍕', emojis: ['🍕','🍔','🌮','🌯','🥪','🥗','🍜','🍝','🍛','🍣','🍱','🍤','🍗','🍖','🥩','🍳','🥚','🧀','🥞','🧇','🥓','🌭','🥙','🧆','🥚','🍟','🥐','🥨','🧁','🎂','🍰','🍩','🍪','🍫','🍬','🍭','🧃','🥤','🍺','🍻','🥂','🍷','🥃','☕','🧋'] },
  { name: 'Animals', icon: '🐶', emojis: ['🐶','🐱','🐭','🐹','🐰','🦊','🐻','🐼','🐨','🐯','🦁','🐮','🐷','🐸','🐵','🙈','🙉','🙊','🐔','🐧','🐦','🐤','🦆','🦅','🦉','🦇','🐺','🐗','🐴','🦄','🐝','🐛','🦋','🐌','🐞','🐜','🪲','🐢','🐍','🦎','🦖','🦕','🐙','🦑','🦐','🦀','🐡','🐠','🐟','🐬','🐳','🐋','🦈','🐊','🐆','🐅','🦓','🦍','🐘','🦏','🦛','🦒','🦘','🐃','🐂','🐄','🐎','🐖','🐏','🐑','🦙','🐐','🦌','🐕','🐩','🦮','🐈','🐓','🦃','🦤','🦚','🦜','🦢','🦩','🕊️'] },
  { name: 'Flags', icon: '🏁', emojis: ['🏁','🚩','🎌','🏴','🏳️','🏳️‍🌈','🏳️‍⚧️','🏴‍☠️','🇺🇸','🇬🇧','🇪🇸','🇲🇽','🇧🇷','🇦🇷','🇨🇴','🇵🇷','🇨🇷','🇵🇦','🇩🇴','🇨🇺','🇻🇪','🇵🇪','🇨🇱','🇧🇴','🇪🇨','🇵🇾','🇺🇾','🇫🇷','🇩🇪','🇮🇹','🇯🇵','🇨🇳','🇰🇷','🇷🇺','🇨🇦','🇦🇺'] },
]

const activeEmojis = computed(() => {
  const cat = categories.find(c => c.name === activeCategory.value)
  return cat ? cat.emojis : []
})

const filteredEmojis = computed(() => {
  if (search.value.trim()) {
    const q = search.value.toLowerCase()
    return categories.flatMap(c => c.emojis).filter(e => e.includes(q)).slice(0, 60)
  }
  return activeEmojis.value
})
</script>

<style scoped>
.emoji-picker {
  background: var(--bg2, #1e1e2e);
  border: 1px solid var(--border, rgba(255,255,255,.1));
  border-radius: 12px;
  padding: 12px;
  width: 300px;
  max-height: 320px;
  display: flex;
  flex-direction: column;
  box-shadow: 0 8px 32px rgba(0,0,0,.4);
}
.emoji-categories {
  display: flex;
  gap: 2px;
  margin-bottom: 8px;
  flex-wrap: wrap;
}
.emoji-cat-btn {
  background: none;
  border: 1px solid transparent;
  border-radius: 6px;
  padding: 4px 6px;
  font-size: 1rem;
  cursor: pointer;
  transition: background .15s;
}
.emoji-cat-btn.active,
.emoji-cat-btn:hover {
  background: rgba(240,165,0,.15);
  border-color: rgba(240,165,0,.3);
}
.emoji-grid {
  display: grid;
  grid-template-columns: repeat(8, 1fr);
  gap: 2px;
  overflow-y: auto;
  flex: 1;
}
.emoji-btn {
  background: none;
  border: 1px solid transparent;
  border-radius: 6px;
  padding: 4px;
  font-size: 1.2rem;
  cursor: pointer;
  transition: background .1s;
  line-height: 1;
}
.emoji-btn:hover {
  background: rgba(240,165,0,.15);
  border-color: rgba(240,165,0,.2);
}
</style>
