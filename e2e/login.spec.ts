import { expect, test } from '@playwright/test'
import { demoPassword, logIn } from './helpers.ts'

test('log in and log out', async ({ page }) => {
  // Not logged in: sent to the login page.
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()

  await page.getByLabel('Email').fill(process.env.ADMIN_EMAIL!)
  await page.getByLabel('Password').fill(process.env.ADMIN_PASSWORD!)
  await page.getByRole('button', { name: 'Log in' }).click()

  // Logged in as admin: the home page and the Users menu item.
  await expect(page.getByRole('heading', { name: 'My holiday' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Users' })).toBeVisible()

  await page.getByRole('button', { name: 'Log out' }).click()
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()
})

test('wrong password shows an error', async ({ page }) => {
  await page.goto('/login')

  await page.getByLabel('Email').fill(process.env.ADMIN_EMAIL!)
  await page.getByLabel('Password').fill('wrong-password')
  await page.getByRole('button', { name: 'Log in' }).click()

  await expect(page.getByRole('alert')).toHaveText('Wrong email or password')
})

// Each role sees its own menu. Uses the demo users (SEED_DEMO_DATA=true).
test('each role sees the right menu', async ({ page }) => {
  await logIn(page, 'accounting@example.com', demoPassword)
  await expect(page.getByRole('link', { name: 'Holiday liability' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Users' })).toHaveCount(0)
  await page.getByRole('button', { name: 'Log out' }).click()

  await logIn(page, 'anna@example.com', demoPassword)
  await expect(page.getByRole('link', { name: 'My requests' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Balances' })).toHaveCount(0)
})
