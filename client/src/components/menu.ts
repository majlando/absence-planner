// The pages in the menu, and which roles may see them.
export const menu = [
  { to: '/', label: 'Home', roles: ['Employee', 'Accounting', 'Admin'] },
  { to: '/requests', label: 'My requests', roles: ['Employee', 'Accounting', 'Admin'] },
  { to: '/users', label: 'Users', roles: ['Admin'] },
  { to: '/rules', label: 'Rules', roles: ['Admin'] },
  { to: '/calendar', label: 'Calendar', roles: ['Admin'] },
  { to: '/employees', label: 'Employees', roles: ['Accounting', 'Admin'] },
  { to: '/balances', label: 'Balances', roles: ['Accounting', 'Admin'] },
  { to: '/requests/pending', label: 'Pending requests', roles: ['Accounting', 'Admin'] },
  { to: '/requests/overview', label: 'Holiday overview', roles: ['Accounting', 'Admin'] },
  { to: '/liability', label: 'Holiday liability', roles: ['Accounting', 'Admin'] },
  { to: '/profile', label: 'My profile', roles: ['Employee', 'Accounting', 'Admin'] },
  { to: '/password', label: 'Change password', roles: ['Employee', 'Accounting', 'Admin'] },
]

export function menuFor(role: string) {
  return menu.filter((item) => item.roles.includes(role))
}
