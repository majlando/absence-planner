// The admin logs in, sees the welcome page, and logs out.
import { expect, test } from '@playwright/test'

test('log in and log out', async ({ page }) => {
  // Not logged in: redirected to the login page.
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()

  await page.getByLabel('Email').fill(process.env.ADMIN_EMAIL!)
  await page.getByLabel('Password').fill(process.env.ADMIN_PASSWORD!)
  await page.getByRole('button', { name: 'Log in' }).click()

  // Logged in as admin: the home page and the Users menu item.
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Users' })).toBeVisible()

  await page.getByRole('button', { name: 'Log out' }).click()
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()
})
