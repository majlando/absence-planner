import { expect, test } from 'vitest'
import { menuFor } from './menu.ts'

test('admin sees the admin and accounting pages', () => {
  expect(menuFor('Admin').map((item) => item.label)).toEqual([
    'Home',
    'My requests',
    'Users',
    'Rules',
    'Calendar',
    'Employees',
    'Balances',
    'Pending requests',
    'Holiday overview',
    'Holiday liability',
    'My profile',
    'Change password',
  ])
})

test('employee does not see the admin or accounting pages', () => {
  expect(menuFor('Employee').map((item) => item.label)).toEqual(['Home', 'My requests', 'My profile', 'Change password'])
})

test('accounting sees the employees, balances and requests pages', () => {
  expect(menuFor('Accounting').map((item) => item.label)).toEqual([
    'Home',
    'My requests',
    'Employees',
    'Balances',
    'Pending requests',
    'Holiday overview',
    'Holiday liability',
    'My profile',
    'Change password',
  ])
})
