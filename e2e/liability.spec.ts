import { expect, test } from '@playwright/test'
import { demoPassword, logIn } from './helpers.ts'

// Uses the demo data (SEED_DEMO_DATA=true): Anna has worked since 2021, so she has holiday left.
test('accounting sees the holiday liability in DKK', async ({ page }) => {
  await logIn(page, 'accounting@example.com', demoPassword)
  await page.getByRole('link', { name: 'Holiday liability' }).click()

  await expect(page.getByRole('heading', { name: 'Holiday liability' })).toBeVisible()
  const anna = page.getByRole('row').filter({ hasText: 'Anna Jensen' })
  await expect(anna).toBeVisible()
  // Her total (the last cell) is more than zero.
  await expect(anna.getByRole('cell').last()).not.toHaveText('0,00')
  await expect(page.getByRole('row', { name: /Company total/ })).toBeVisible()
})
