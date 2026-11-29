import { expect, test, type Page } from '@playwright/test'

async function logIn(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Log in' }).click()
  // Wait until logged in, before going to another page.
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
}

async function createUser(page: Page, email: string, role: string) {
  await page.goto('/users/new')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill('first-password')
  await page.getByLabel('Role').selectOption(role)
  await page.getByRole('button', { name: 'Save' }).click()
  await expect(page.getByRole('link', { name: email })).toBeVisible()
}

test('accounting registers an employee, who sees it on My profile', async ({ page }) => {
  // New emails every run, because emails must be unique.
  const accounting = `accounting-${Date.now()}@example.com`
  const employee = `employee-${Date.now()}@example.com`

  // The admin creates an accounting user and an employee.
  await logIn(page, process.env.ADMIN_EMAIL!, process.env.ADMIN_PASSWORD!)
  await createUser(page, accounting, 'Accounting')
  await createUser(page, employee, 'Employee')
  await page.getByRole('button', { name: 'Log out' }).click()

  // The employee has no employment details yet.
  await logIn(page, employee, 'first-password')
  await page.getByRole('link', { name: 'My profile' }).click()
  await expect(page.getByText('No employment registered')).toBeVisible()
  await page.getByRole('button', { name: 'Log out' }).click()

  // Accounting adds employment details, a part-time schedule and a salary.
  await logIn(page, accounting, 'first-password')
  await page.getByRole('link', { name: 'Employees' }).click()
  await page.getByRole('link', { name: employee }).click()

  const details = page.getByRole('form', { name: 'Employment details' })
  await details.getByLabel('Name').fill('Test Person')
  await details.getByLabel('Start date').fill('2026-01-01')
  await details.getByRole('button', { name: 'Save' }).click()
  await expect(page.getByText('Name: Test Person')).toBeVisible()

  const schedule = page.getByRole('form', { name: 'New work schedule' })
  await schedule.getByLabel('Start date').fill('2026-06-01')
  await schedule.getByLabel('Friday').fill('0')
  await schedule.getByRole('button', { name: 'Add schedule' }).click()
  await expect(page.getByRole('cell', { name: '30', exact: true })).toBeVisible() // 4 × 7.5 hours

  const salary = page.getByRole('form', { name: 'New salary' })
  await salary.getByLabel('Start date').fill('2026-01-01')
  await salary.getByLabel('Monthly salary (DKK)').fill('38000')
  await salary.getByRole('button', { name: 'Add salary' }).click()
  await expect(page.getByRole('cell', { name: '38000 DKK' })).toBeVisible()
  await page.getByRole('button', { name: 'Log out' }).click()

  // The employee now sees their own details.
  await logIn(page, employee, 'first-password')
  await page.getByRole('link', { name: 'My profile' }).click()
  await expect(page.getByText('Name: Test Person')).toBeVisible()
  await expect(page.getByRole('cell', { name: '38000 DKK' })).toBeVisible()
})
