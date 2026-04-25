import { test, expect } from './fixtures.js'
import { registerUser, uniqueEmail } from './helpers/api.js'

test.describe('Auth — Login', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login')
  })

  test('renders login form with email, password and submit button', async ({ page }) => {
    await expect(page.locator('input[type="email"]')).toBeVisible()
    await expect(page.locator('input[type="password"]')).toBeVisible()
    await expect(page.getByRole('button', { name: /Sign In/i })).toBeVisible()
  })

  test('shows Videx logo text on the login page', async ({ page }) => {
    await expect(page.locator('.auth-logo')).toContainText('Videx')
  })

  test('stays on login page when wrong credentials are submitted', async ({ page }) => {
    await page.locator('input[type="email"]').fill('nobody@example.com')
    await page.locator('input[type="password"]').fill('wrongpassword')
    await page.getByRole('button', { name: /Sign In/i }).click()
    // Should remain on the login page (either reloads or shows error)
    await page.waitForTimeout(3000)
    await expect(page).toHaveURL('/login')
    // Login form should still be present
    await expect(page.locator('input[type="email"]')).toBeVisible()
  })

  test('sign in link redirects to /register', async ({ page }) => {
    await page.getByRole('link', { name: 'Create one' }).click()
    await expect(page).toHaveURL('/register')
  })

  test('password toggle shows/hides password text', async ({ page }) => {
    await page.locator('input[type="password"]').fill('mysecret')
    await expect(page.locator('input[type="password"]')).toBeVisible()
    // click the eye button to toggle
    await page.locator('.input-group button').click()
    await expect(page.locator('input[type="text"]')).toBeVisible()
    // toggle back
    await page.locator('.input-group button').click()
    await expect(page.locator('input[type="password"]')).toBeVisible()
  })

  test('successful login as Client redirects to /videos', async ({ page, request }) => {
    const email = uniqueEmail('login_client')
    await registerUser(request, {
      firstName: 'Test', lastName: 'User',
      email, password: 'Password123!', role: 'Client'
    })
    await page.locator('input[type="email"]').fill(email)
    await page.locator('input[type="password"]').fill('Password123!')
    await page.getByRole('button', { name: /Sign In/i }).click()
    await expect(page).toHaveURL('/videos', { timeout: 10000 })
  })

  test('successful login as BusinessOwner redirects to /dashboard', async ({ page, request }) => {
    const email = uniqueEmail('login_owner')
    await registerUser(request, {
      firstName: 'Biz', lastName: 'Owner',
      email, password: 'Password123!', role: 'BusinessOwner'
    })
    await page.locator('input[type="email"]').fill(email)
    await page.locator('input[type="password"]').fill('Password123!')
    await page.getByRole('button', { name: /Sign In/i }).click()
    await expect(page).toHaveURL('/dashboard', { timeout: 10000 })
  })

  test('after login navbar shows user dropdown and no Login link', async ({ page, request }) => {
    const email = uniqueEmail('login_navbar')
    await registerUser(request, {
      firstName: 'Nav', lastName: 'Test',
      email, password: 'Password123!', role: 'Client'
    })
    await page.locator('input[type="email"]').fill(email)
    await page.locator('input[type="password"]').fill('Password123!')
    await page.getByRole('button', { name: /Sign In/i }).click()
    await page.waitForURL('/videos', { timeout: 10000 })
    // User dropdown (avatar) should be visible instead of Login link
    await expect(page.locator('.dropdown-toggle')).toBeVisible()
    await expect(page.getByRole('link', { name: 'Login' })).not.toBeVisible()
  })
})

test.describe('Auth — Register', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/register')
  })

  test('renders all registration fields', async ({ page }) => {
    await expect(page.locator('input[type="text"]').first()).toBeVisible()
    await expect(page.locator('input[type="email"]')).toBeVisible()
    await expect(page.locator('input[type="password"]').first()).toBeVisible()
  })

  test('shows Videx logo text on the register page', async ({ page }) => {
    await expect(page.locator('.auth-logo')).toContainText('Videx')
  })

  test('shows role selection cards', async ({ page }) => {
    await expect(page.locator('text=Business Owner')).toBeVisible()
    await expect(page.locator('text=Client')).toBeVisible()
  })

  test('register link redirects to /login', async ({ page }) => {
    await page.getByRole('link', { name: /Sign in/i }).click()
    await expect(page).toHaveURL('/login')
  })

  test('shows validation error when passwords do not match', async ({ page }) => {
    await page.locator('input').nth(0).fill('John')
    await page.locator('input').nth(1).fill('Doe')
    await page.locator('input[type="email"]').fill('john@example.com')
    // Select Client role (already default)
    await page.locator('input[type="password"]').first().fill('Password123!')
    await page.locator('input[type="password"]').last().fill('DifferentPass!')
    await page.getByRole('button', { name: /Create Account/i }).click()
    await expect(page.locator('.alert-danger')).toBeVisible({ timeout: 5000 })
  })

  test('successful registration as Client redirects to /videos', async ({ page }) => {
    const email = uniqueEmail('reg_client')
    // Fill first name, last name
    await page.locator('input').nth(0).fill('Jane')
    await page.locator('input').nth(1).fill('Smith')
    await page.locator('input[type="email"]').fill(email)
    // Client role is already selected by default
    await page.locator('input[type="password"]').first().fill('Password123!')
    await page.locator('input[type="password"]').last().fill('Password123!')
    await page.getByRole('button', { name: /Create Account/i }).click()
    await expect(page).toHaveURL('/videos', { timeout: 10000 })
  })

  test('successful registration as BusinessOwner redirects to /dashboard', async ({ page }) => {
    const email = uniqueEmail('reg_owner')
    await page.locator('input').nth(0).fill('Biz')
    await page.locator('input').nth(1).fill('Owner')
    await page.locator('input[type="email"]').fill(email)
    // Click Business Owner role card
    await page.locator('text=Business Owner').click()
    await page.locator('input[type="password"]').first().fill('Password123!')
    await page.locator('input[type="password"]').last().fill('Password123!')
    await page.getByRole('button', { name: /Create Account/i }).click()
    await expect(page).toHaveURL('/dashboard', { timeout: 10000 })
  })
})

test.describe('Auth — Protected Routes', () => {
  test('accessing /dashboard without login redirects to /login', async ({ page }) => {
    await page.goto('/dashboard')
    await expect(page).toHaveURL(/\/login/, { timeout: 5000 })
  })

  test('accessing /dashboard/profile without login redirects to /login', async ({ page }) => {
    await page.goto('/dashboard/profile')
    await expect(page).toHaveURL(/\/login/, { timeout: 5000 })
  })
})
