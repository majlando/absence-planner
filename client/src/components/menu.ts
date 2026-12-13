// The pages in the menu, and which roles may see them.
export const menu = [
  // Everyone's own pages first.
  { to: '/', label: 'Home', roles: ['Employee', 'Accounting', 'Admin'] },
  // The accountant and system owner logins have no employment: their own holiday is on their employee login.
  { to: '/requests', label: 'My requests', roles: ['Employee'] },
  { to: '/transfers', label: 'Transfer holiday', roles: ['Employee'] },
  { to: '/requests/overview', label: 'Holiday overview', roles: ['Employee', 'Accounting', 'Admin'] },
  { to: '/profile', label: 'My profile', roles: ['Employee', 'Accounting', 'Admin'] },
  // Then accounting's pages, then the admin's.
  { to: '/employees', label: 'Employees', roles: ['Accounting', 'Admin'] },
  { to: '/balances', label: 'Balances', roles: ['Accounting', 'Admin'] },
  { to: '/requests/pending', label: 'Pending requests', roles: ['Accounting', 'Admin'] },
  { to: '/users', label: 'Users', roles: ['Admin'] },
  { to: '/rules', label: 'Rules', roles: ['Admin'] },
  { to: '/calendar', label: 'Calendar', roles: ['Admin'] },
]

export function menuFor(role: string) {
  return menu.filter((item) => item.roles.includes(role))
}
