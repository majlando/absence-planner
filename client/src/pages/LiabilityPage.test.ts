import { expect, test } from 'vitest'
import { dkk } from './LiabilityPage.tsx'

test('amounts are shown in Danish style with 2 decimals', () => {
  expect(dkk(9599.74)).toBe('9.599,74')
  expect(dkk(30000)).toBe('30.000,00')
})
