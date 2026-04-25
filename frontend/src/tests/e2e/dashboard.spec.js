import { test, expect } from './fixtures.js'
import { registerUser, uniqueEmail, injectAuth } from './helpers/api.js'

// Shared owner credentials created once per worker
let ownerAuth = null
const OWNER_EMAIL = 'e2e_dash_owner@test.com'
const OWNER_PASS = 'Password123x'

test.describe('Dashboard — Owner', () => {
  test.beforeAll(async ({ request }) => {
    // Try to register; if already exists, login instead
    const data = await registerUser(request, {
      firstName: 'Dash', lastName: 'Owner',
      email: OWNER_EMAIL, password: OWNER_PASS, role: 'BusinessOwner'
    })
    if (data.token) {
      ownerAuth = data
    } else {
      // Already registered — login
      const r = await request.post('http://localhost:5225/api/v1/auth/login', {
        data: { email: OWNER_EMAIL, password: OWNER_PASS }
      })
      ownerAuth = await r.json()
    }
  })

  test('dashboard overview loads with welcome message', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await expect(page.locator('text=Welcome back')).toBeVisible({ timeout: 10000 })
  })

  test('dashboard sidebar shows all menu items', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    const sidebar = page.locator('.dashboard-sidebar')
    await expect(sidebar.locator('text=Overview')).toBeVisible()
    await expect(sidebar.locator('text=Business Profile')).toBeVisible()
    await expect(sidebar.locator('text=Locations')).toBeVisible()
    await expect(sidebar.locator('text=Videos')).toBeVisible()
    await expect(sidebar.locator('text=Subscription')).toBeVisible()
  })

  test('dashboard shows stat cards', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await page.waitForTimeout(2000)
    // Stat cards for locations, videos, views, subscription
    await expect(page.locator('.stat-card').first()).toBeVisible({ timeout: 8000 })
  })

  test('dashboard shows quick actions', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await expect(page.locator('text=Upload Video')).toBeVisible({ timeout: 8000 })
    await expect(page.locator('text=Add Location')).toBeVisible()
  })

  test('Business Profile link navigates to /dashboard/profile', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await page.locator('.sidebar-link', { hasText: 'Business Profile' }).click()
    await expect(page).toHaveURL('/dashboard/profile')
  })

  test('Locations link navigates to /dashboard/locations', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await page.locator('.sidebar-link', { hasText: 'Locations' }).click()
    await expect(page).toHaveURL('/dashboard/locations')
  })

  test('Videos link navigates to /dashboard/videos', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await page.locator('.sidebar-link', { hasText: 'Videos' }).click()
    await expect(page).toHaveURL('/dashboard/videos')
  })

  test('Subscription link navigates to /dashboard/subscription', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard')
    await page.locator('.sidebar-link', { hasText: 'Subscription' }).click()
    await expect(page).toHaveURL('/dashboard/subscription')
  })

  test('dashboard/profile shows the business profile form or no-business state', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard/profile')
    await page.waitForTimeout(2000)
    // Either shows a form or a "No Business Yet" message
    const hasForm = await page.locator('form').count()
    const hasNoBusiness = await page.locator('text=No Business Yet').count()
    expect(hasForm + hasNoBusiness).toBeGreaterThan(0)
  })

  test('dashboard/locations shows locations page', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard/locations')
    await page.waitForTimeout(2000)
    // Should show either locations or empty state
    const hasAddBtn = await page.locator('text=Add Location').count()
    const hasWarning = await page.locator('.alert').count()
    expect(hasAddBtn + hasWarning).toBeGreaterThan(0)
  })

  test('dashboard/videos shows videos management page', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard/videos')
    await page.waitForTimeout(2000)
    const hasUploadBtn = await page.locator('text=Upload Video').count()
    const hasWarning = await page.locator('.alert').count()
    expect(hasUploadBtn + hasWarning).toBeGreaterThan(0)
  })

  test('dashboard/subscription shows subscription page', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/dashboard/subscription')
    await page.waitForTimeout(2000)
    // Subscription page should show something
    await expect(page.locator('h4, h2, h3, .videx-card').first()).toBeVisible({ timeout: 8000 })
  })

  test('navbar shows Dashboard link when logged in as BusinessOwner', async ({ page }) => {
    await injectAuth(page, ownerAuth)
    await page.goto('/')
    await expect(page.getByRole('link', { name: 'Dashboard' })).toBeVisible()
  })

  test('dashboard page is protected and redirects to login when not authenticated', async ({ page }) => {
    // Do NOT inject auth - go to dashboard as anonymous user
    await page.goto('/dashboard')
    await page.waitForTimeout(500)
    // Router guard should redirect to /login
    await expect(page).toHaveURL(/\/login/, { timeout: 5000 })
  })
})

test.describe('Dashboard — Client Role Redirect', () => {
  let clientAuth = null
  const CLIENT_EMAIL = 'e2e_client_redir@test.com'

  test.beforeAll(async ({ request }) => {
    const data = await registerUser(request, {
      firstName: 'Redir', lastName: 'Client',
      email: CLIENT_EMAIL, password: OWNER_PASS, role: 'Client'
    })
    if (data.token) {
      clientAuth = data
    } else {
      const r = await request.post('http://localhost:5225/api/v1/auth/login', {
        data: { email: CLIENT_EMAIL, password: OWNER_PASS }
      })
      clientAuth = await r.json()
    }
  })

  test('Client accessing /dashboard gets redirected to home', async ({ page }) => {
    await injectAuth(page, clientAuth)
    await page.goto('/dashboard')
    await page.waitForTimeout(1000)
    await expect(page).toHaveURL('/')
  })

  test('Client navbar does NOT show Dashboard link', async ({ page }) => {
    await injectAuth(page, clientAuth)
    await page.goto('/')
    await expect(page.getByRole('link', { name: 'Dashboard' })).not.toBeVisible()
  })
})
