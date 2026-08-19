import { ref } from 'vue'
import { defineStore } from 'pinia'

export const useProductStore = defineStore('product', () => {
  const active = ref(null)

  function setProduct(name) {
    active.value = name
  }

  return { active, setProduct }
})
