// Shared helpers for the end-to-end tests.
import { expect, type Page } from '@playwright/test'

// Logs in and waits until the Log out button is visible.
export async function logIn(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Log in' }).click()
  // Wait until logged in before going to another page.
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
}
