import { expect, test } from 'vitest'
import { expiresSoon } from './BalanceTable.tsx'

const balance = {
  account: 'Weeks1To5',
  periodStart: '2025-09-01',
  usableFrom: '2025-09-01',
  expires: '2026-12-31',
  earned: 184.704,
  used: 0,
  remaining: 10,
}

test('holiday left that expires within 3 months gives a warning', () => {
  expect(expiresSoon(balance, '2026-10-01')).toBe(true)
  expect(expiresSoon(balance, '2026-12-31')).toBe(true)
})

test('holiday that expires later than 3 months gives no warning', () => {
  expect(expiresSoon(balance, '2026-09-30')).toBe(false)
})

test('no holiday left gives no warning', () => {
  expect(expiresSoon({ ...balance, remaining: 0 }, '2026-12-01')).toBe(false)
})
