/**
 * Sets the app locale to English in localStorage before each page load.
 * Import and call this in beforeEach blocks that need English text.
 */
export async function setEnglishLocale(page) {
  await page.addInitScript(() => {
    localStorage.setItem('videx-locale', 'en')
  })
}
