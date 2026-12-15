// The full holiday request flow: an admin creates an employee, the employee requests holiday, and the admin approves it.
import { expect, test } from '@playwright/test'
import { logIn } from './helpers.ts'

// A date as yyyy-mm-dd in local time ('sv-SE' happens to use that format).
function dateText(date: Date) {
  return date.toLocaleDateString('sv-SE')
}

// A Tuesday about 10 weeks from now: far enough ahead to avoid the "short notice" warning.
// Tuesday, because it is never Easter or Whit Monday. The default schedule gives 7.5 hours.
function tuesdayInTenWeeks() {
  const day = new Date()
  day.setDate(day.getDate() + 70)
  while (day.getDay() !== 2) day.setDate(day.getDate() + 1)
  return dateText(day)
}

test('an employee requests holiday, accounting approves it, and the balance goes down', async ({ page }) => {
  // A fresh email and name on every run, because emails must be unique.
  const employee = `request-${Date.now()}@example.com`
  const name = `Request Person ${Date.now()}`
  const holiday = tuesdayInTenWeeks()

  // The admin creates an employee with 40 hours of holiday. Admins may do everything accounting can.
  await logIn(page, process.env.ADMIN_EMAIL!, process.env.ADMIN_PASSWORD!)
  await page.goto('/users/new')
  await page.getByLabel('Email').fill(employee)
  await page.getByLabel('Password').fill('first-password')
  await page.getByLabel('Role').selectOption('Employee')
  await page.getByRole('button', { name: 'Save' }).click()
  await expect(page.getByRole('link', { name: employee })).toBeVisible()

  await page.getByRole('link', { name: 'Employees', exact: true }).click()
  await page.getByRole('row', { name: employee }).getByRole('link', { name: 'Register employment' }).click()
  const details = page.getByRole('form', { name: 'Employment details' })
  await details.getByLabel('Name').fill(name)
  await details.getByLabel('Start date').fill(dateText(new Date()))
  await details.getByRole('button', { name: 'Save' }).click()

  const entry = page.getByRole('form', { name: 'Opening balance or correction' })
  await entry.getByLabel('Account').selectOption('Weeks 1–5')
  await entry.getByLabel('Type').selectOption('Opening balance')
  await entry.getByLabel('Date').fill(dateText(new Date()))
  await entry.getByLabel('Hours').fill('40')
  await entry.getByRole('button', { name: 'Add' }).click()
  await expect(page.getByRole('status')).toHaveText('Saved')
  await page.getByRole('button', { name: 'Log out' }).click()

  // The employee fills in a one-day request on the home page, sees the cost, then sends it.
  await logIn(page, employee, 'first-password')
  await expect(page.getByRole('cell', { name: '40.00', exact: true }).first()).toBeVisible()
  const form = page.getByRole('form', { name: 'Request holiday' })
  await form.getByLabel('Account').selectOption('Weeks1To5') // by value, because the text includes the hours left
  await form.getByLabel('Start date').fill(holiday)
  await form.getByLabel('End date').fill(holiday)
  await expect(page.getByText('Cost: 7.50 hours')).toBeVisible()
  await expect(page.getByRole('cell', { name: '32.50', exact: true })).toBeVisible()

  await form.getByRole('button', { name: 'Send request' }).click()
  await expect(page.getByRole('status')).toContainText('Request sent')
  await page.getByRole('link', { name: 'My requests' }).click()
  await expect(page.getByRole('cell', { name: 'Pending', exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Log out' }).click()

  // The admin approves it.
  await logIn(page, process.env.ADMIN_EMAIL!, process.env.ADMIN_PASSWORD!)
  await page.getByRole('link', { name: 'Pending requests' }).click()
  const row = page.getByRole('row').filter({ hasText: name })
  // Enter in the comment field must not approve (see PendingRequestsPage). If it did, the steps below would fail.
  await row.getByLabel('Comment').fill('Not enough staff')
  await row.getByLabel('Comment').press('Enter')
  await row.getByLabel('Comment').fill('Enjoy')
  await row.getByRole('button', { name: 'Approve' }).click()
  await expect(page.getByRole('row').filter({ hasText: name })).toHaveCount(0)

  // The holiday overview for that month shows the day as approved (dates are shown day first, e.g. 15-02-2027).
  await page.goto(`/requests/overview?month=${holiday.slice(0, 7)}`)
  await expect(page.getByRole('row').filter({ hasText: name }).getByTitle(`${name} ${holiday.split('-').reverse().join('-')}: Approved`)).toHaveText('A')
  await page.getByRole('button', { name: 'Log out' }).click()

  // The employee sees the request approved and 7.5 hours less on the home page.
  await logIn(page, employee, 'first-password')
  await expect(page.getByRole('cell', { name: '32.50', exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'My requests' }).click()
  await expect(page.getByRole('cell', { name: 'Approved', exact: true })).toBeVisible()
  await expect(page.getByRole('cell', { name: 'Enjoy', exact: true })).toBeVisible()
})
