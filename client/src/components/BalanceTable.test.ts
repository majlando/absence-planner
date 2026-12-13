import { expect, test } from 'vitest'
import { expiresSoon, holidayYearLabel, usableNow } from './BalanceTable.tsx'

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
  expect(expiresSoon(balance, '2026-09-30')).toBe(false) // more than 3 months
})

test('a holiday year is shown in words', () => {
  expect(holidayYearLabel('Weeks1To5', '2025-09-01')).toBe('Sep 2025 – Aug 2026')
  expect(holidayYearLabel('Week6', '2025-01-01')).toBe('2025')
})

test('usable now only counts holiday that can be used today', () => {
  // Arrange: week 6 from 2026 can't be used until 1 May 2027.
  const week6 = { ...balance, account: 'Week6', periodStart: '2026-01-01', usableFrom: '2027-05-01', remaining: 30 }

  // Act
  const hours = usableNow([balance, week6], 'Week6', '2026-12-13')

  // Assert
  expect(hours).toBe(0)
  expect(usableNow([balance, week6], 'Weeks1To5', '2026-12-13')).toBe(10)
})
