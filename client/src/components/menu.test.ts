import { expect, test } from 'vitest'
import { menuFor } from './menu.ts'

test('admin sees the admin and accounting pages', () => {
  expect(menuFor('Admin').map((item) => item.label)).toEqual([
    'Home',
    'Users',
    'Rules',
    'Calendar',
    'Employees',
    'Balances',
    'My profile',
    'Change password',
  ])
})

test('employee does not see the admin or accounting pages', () => {
  expect(menuFor('Employee').map((item) => item.label)).toEqual(['Home', 'My profile', 'Change password'])
})

test('accounting sees the employees and balances pages', () => {
  expect(menuFor('Accounting').map((item) => item.label)).toEqual(['Home', 'Employees', 'Balances', 'My profile', 'Change password'])
})
