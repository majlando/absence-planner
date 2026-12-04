import { expect, type Page } from '@playwright/test'

// The demo users' password (SEED_DEMO_DATA=true in .env).
export const demoPassword = 'demo-password'

export async function logIn(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Log in' }).click()
  // Wait until logged in, before going to another page.
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
}
