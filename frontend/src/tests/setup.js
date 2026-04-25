import { config } from '@vue/test-utils'
import { createI18n } from 'vue-i18n'
import en from '@/i18n/en'
import es from '@/i18n/es'
import { createPinia } from 'pinia'
import { setActivePinia } from 'pinia'
import { beforeEach, vi } from 'vitest'

// Global i18n for tests (use English for predictable strings)
const i18n = createI18n({
  legacy: false,
  locale: 'en',
  fallbackLocale: 'en',
  messages: { en, es },
})

config.global.plugins = [i18n]
config.global.stubs = {
  RouterLink: { template: '<a><slot /></a>' },
  RouterView: { template: '<div />' },
}

beforeEach(() => {
  setActivePinia(createPinia())
})

// Stub Bootstrap Modal globally
vi.stubGlobal('bootstrap', {
  Modal: class {
    constructor() {}
    show() {}
    hide() {}
    dispose() {}
  }
})
