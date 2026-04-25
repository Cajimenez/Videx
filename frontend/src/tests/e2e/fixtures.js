import { test as base } from '@playwright/test'

/**
 * Extended test fixture that:
 * 1. Sets the app locale to English via localStorage before each page load
 * 2. Exposes `injectAuth` helper
 */
export const test = base.extend({
  page: async ({ page }, use) => {
    // Force English locale before every page navigation
    await page.addInitScript(() => {
      localStorage.setItem('videx-locale', 'en')
    })
    await use(page)
  },
})

export { expect } from '@playwright/test'
