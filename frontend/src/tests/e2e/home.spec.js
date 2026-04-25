import { test, expect } from './fixtures.js'

test.describe('Home Page', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/')
  })

  test('displays the hero section with correct headings', async ({ page }) => {
    await expect(page.getByRole('heading', { level: 1 })).toContainText('Monitor Your Business')
    await expect(page.locator('text=From Anywhere')).toBeVisible()
  })

  test('displays Start Free Trial and Browse Videos buttons', async ({ page }) => {
    await expect(page.getByRole('link', { name: 'Start Free Trial' })).toBeVisible()
    await expect(page.getByRole('main').getByRole('link', { name: 'Browse Videos' })).toBeVisible()
  })

  test('Start Free Trial link navigates to /register', async ({ page }) => {
    await page.getByRole('link', { name: 'Start Free Trial' }).click()
    await expect(page).toHaveURL('/register')
  })

  test('Browse Videos hero link navigates to /videos', async ({ page }) => {
    await page.getByRole('main').getByRole('link', { name: 'Browse Videos' }).click()
    await expect(page).toHaveURL('/videos')
  })

  test('displays features section with Everything you need heading', async ({ page }) => {
    await expect(page.getByRole('heading', { name: 'Everything you need' })).toBeVisible()
  })

  test('displays pricing section with $40/mo', async ({ page }) => {
    await expect(page.getByRole('heading', { name: /\$40/ })).toBeVisible()
  })

  test('displays stats section with 500+ businesses', async ({ page }) => {
    await expect(page.locator('text=500+')).toBeVisible()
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
})
