import { expect, test, type Page } from '@playwright/test'

async function logIn(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Log in' }).click()
  // Wait until logged in, before going to another page.
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
}

test('accounting adds an opening balance, which the employee sees on the home page', async ({ page }) => {
  // New email and name every run, because emails must be unique.
  const employee = `balance-${Date.now()}@example.com`
  const name = `Balance Person ${Date.now()}`

  // The admin creates an employee. Admins may do everything accounting can.
  await logIn(page, process.env.ADMIN_EMAIL!, process.env.ADMIN_PASSWORD!)
  await page.goto('/users/new')
  await page.getByLabel('Email').fill(employee)
  await page.getByLabel('Password').fill('first-password')
  await page.getByLabel('Role').selectOption('Employee')
  await page.getByRole('button', { name: 'Save' }).click()
  await expect(page.getByRole('link', { name: employee })).toBeVisible()

  // Employment details, then an opening balance of 20 hours.
  await page.getByRole('link', { name: 'Employees' }).click()
  await page.getByRole('link', { name: employee }).click()
  const details = page.getByRole('form', { name: 'Employment details' })
  await details.getByLabel('Name').fill(name)
  await details.getByLabel('Start date').fill('2026-01-01')
  await details.getByRole('button', { name: 'Save' }).click()

  const entry = page.getByRole('form', { name: 'Opening balance or correction' })
  await entry.getByLabel('Account').selectOption('Weeks 1–5')
  await entry.getByLabel('Type').selectOption('Opening balance')
  await entry.getByLabel('Date').fill('2026-01-01')
  await entry.getByLabel('Hours').fill('20')
  await entry.getByRole('button', { name: 'Add' }).click()
  await expect(page.getByRole('status')).toHaveText('Saved')

  // The employee is on the balances page.
  await page.getByRole('link', { name: 'Balances' }).click()
  await expect(page.getByRole('link', { name }).first()).toBeVisible()
  await page.getByRole('button', { name: 'Log out' }).click()

  // The employee sees their balances on the home page.
  await logIn(page, employee, 'first-password')
  await expect(page.getByRole('heading', { name: 'My holiday' })).toBeVisible()
  await expect(page.getByRole('cell', { name: 'Weeks 1–5' }).first()).toBeVisible()
})
