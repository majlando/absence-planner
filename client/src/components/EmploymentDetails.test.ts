git switch mainimport { expect, test } from 'vitest'
import { weekHours } from './EmploymentDetails.tsx'

test('the default schedule is 37 hours a week', () => {
  const schedule = {
    startDate: '2026-01-01',
    monday: 7.5,
    tuesday: 7.5,
    wednesday: 7.5,
    thursday: 7.5,
    friday: 7,
    saturday: 0,
    sunday: 0,
  }

  expect(weekHours(schedule)).toBe(37)
})
