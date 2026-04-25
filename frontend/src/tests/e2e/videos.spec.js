import { test, expect } from './fixtures.js'

test.describe('Video Browse Page (/videos)', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/videos')
  })

  test('renders the Browse Videos heading', async ({ page }) => {
    await expect(page.getByRole('heading', { name: /Browse Videos/i })).toBeVisible()
  })

  test('renders the video filter bar with search input', async ({ page }) => {
    // Filter bar should be present
    await expect(page.locator('input[placeholder*="Search"], input[type="text"]').first()).toBeVisible()
  })

  test('shows spinner or video content (not error)', async ({ page }) => {
    // After loading, either videos or empty state should show
    await page.waitForTimeout(2000)
    const hasSpinner = await page.locator('.spinner-border').count()
    const hasContent = await page.locator('.row.g-4, .bi-camera-video-off').count()
    expect(hasSpinner + hasContent).toBeGreaterThan(0)
  })

  test('page does not show error alert on initial load', async ({ page }) => {
    await page.waitForTimeout(2000)
    await expect(page.locator('.alert-danger')).not.toBeVisible()
  })

  test('video count label shows "videos available" text', async ({ page }) => {
    await expect(page.locator('text=videos available')).toBeVisible({ timeout: 5000 })
  })
})
