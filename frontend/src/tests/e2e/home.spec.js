import { test, expect } from './fixtures.js'

test.describe('Home Page (VidexCR umbrella)', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/')
  })

  test('displays the umbrella hero heading', async ({ page }) => {
    const h1 = page.getByRole('heading', { level: 1 })
    // Heading contains either "Una plataforma" (es) or "One platform" (en)
    await expect(h1).toContainText(/plataforma|platform/i)
  })

  test('displays three product cards', async ({ page }) => {
    await expect(page.locator('text=Videx Sports')).toBeVisible()
    await expect(page.locator('text=Videx Empresas')).toBeVisible()
    await expect(page.locator('text=Videx Experiences')).toBeVisible()
  })

  test('Sports card links to /sports', async ({ page }) => {
    const sportsLink = page.getByRole('link', { name: /sports/i }).first()
    await expect(sportsLink).toBeVisible()
    await expect(sportsLink).toHaveAttribute('href', '/sports')
  })

  test('Empresas card links to /empresas', async ({ page }) => {
    const empresasLink = page.getByRole('link', { name: /empresas/i }).first()
    await expect(empresasLink).toBeVisible()
    await expect(empresasLink).toHaveAttribute('href', '/empresas')
  })

  test('Experiences card links to /experiences', async ({ page }) => {
    const expLink = page.getByRole('link', { name: /experiences/i }).first()
    await expect(expLink).toBeVisible()
    await expect(expLink).toHaveAttribute('href', '/experiences')
  })

  test('displays the platform features section', async ({ page }) => {
    await expect(page.locator('text=/Una infraestructura|One infrastructure/i')).toBeVisible()
  })

  test('displays the OC Solutions partner section', async ({ page }) => {
    await expect(page.locator('text=/Empresas socias|Partner companies/i')).toBeVisible()
  })

  test('navbar shows Login and Get Started when not logged in', async ({ page }) => {
    const navbar = page.locator('#navMenu')
    await expect(navbar.getByRole('link', { name: 'Login' })).toBeVisible()
    await expect(navbar.getByRole('link', { name: 'Get Started' })).toBeVisible()
  })

  test('navbar does NOT show Dashboard when not logged in', async ({ page }) => {
    await expect(page.getByRole('link', { name: 'Dashboard' })).not.toBeVisible()
  })

  test('navbar Browse Videos link navigates to /videos', async ({ page }) => {
    await page.locator('#navMenu').getByRole('link', { name: 'Browse Videos' }).click()
    await expect(page).toHaveURL('/videos')
  })

  test('title includes Videx', async ({ page }) => {
    await expect(page).toHaveTitle(/Videx/i)
  })

  test('/sports page loads with pitch background', async ({ page }) => {
    await page.goto('/sports')
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
  })

  test('/empresas page loads with sentinel design', async ({ page }) => {
    await page.goto('/empresas')
    await expect(page.locator('text=/PLATAFORMA EMPRESARIAL/i')).toBeVisible()
  })

  test('/experiences page loads with frames design', async ({ page }) => {
    await page.goto('/experiences')
    await expect(page.locator('text=/VIDEXCR EXPERIENCES/i')).toBeVisible()
  })
})
