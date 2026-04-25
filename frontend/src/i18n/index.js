import { createI18n } from 'vue-i18n'
import en from './en'
import es from './es'

const savedLocale = localStorage.getItem('videx-locale') || 'es'

export const i18n = createI18n({
  legacy: false,
  locale: savedLocale,
  fallbackLocale: 'en',
  messages: { en, es }
})
