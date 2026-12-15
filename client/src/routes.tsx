// All pages and their URLs, loaders (what to fetch) and actions (what to do on submit).
import type { RouteObject } from 'react-router'
import { BalancesPage, balancesLoader } from './pages/BalancesPage.tsx'
import { CalendarPage, calendarAction, calendarLoader } from './pages/CalendarPage.tsx'
import { EmployeePage, employeeAction, employeeLoader } from './pages/EmployeePage.tsx'
import { EmployeesPage, employeesLoader } from './pages/EmployeesPage.tsx'
import { ErrorPage } from './pages/ErrorPage.tsx'
import { HolidayOverviewPage, holidayOverviewLoader } from './pages/HolidayOverviewPage.tsx'
import { HomePage, homeAction, homeLoader } from './pages/HomePage.tsx'
import { MyRequestsPage, myRequestsAction, myRequestsLoader } from './pages/MyRequestsPage.tsx'
import { PendingRequestsPage, pendingRequestsAction, pendingRequestsLoader } from './pages/PendingRequestsPage.tsx'
import { Layout, layoutLoader, logoutAction } from './components/Layout.tsx'
import { LoginPage, loginAction } from './pages/LoginPage.tsx'
import { PasswordPage, passwordAction } from './pages/PasswordPage.tsx'
import { ProfilePage, profileLoader } from './pages/ProfilePage.tsx'
import { RulesPage, rulesLoader } from './pages/RulesPage.tsx'
import { TransferPage, transferAction, transferLoader } from './pages/TransferPage.tsx'
import { UserFormPage, userFormAction, userFormLoader } from './pages/UserFormPage.tsx'
import { UsersPage, usersLoader } from './pages/UsersPage.tsx'

export const routes: RouteObject[] = [
  { path: '/login', element: <LoginPage />, action: loginAction },
  { path: '/logout', action: logoutAction },
  {
    // Pages that need login.
    path: '/',
    element: <Layout />,
    loader: layoutLoader,
    // An unknown address or a failing page shows the error page.
    errorElement: <ErrorPage />,
    children: [
      { index: true, element: <HomePage />, loader: homeLoader, action: homeAction },
      { path: 'users', element: <UsersPage />, loader: usersLoader },
      { path: 'users/new', element: <UserFormPage />, loader: userFormLoader, action: userFormAction },
      { path: 'users/:id', element: <UserFormPage />, loader: userFormLoader, action: userFormAction },
      { path: 'rules', element: <RulesPage />, loader: rulesLoader },
      { path: 'calendar', element: <CalendarPage />, loader: calendarLoader, action: calendarAction },
      { path: 'employees', element: <EmployeesPage />, loader: employeesLoader },
      { path: 'employees/:id', element: <EmployeePage />, loader: employeeLoader, action: employeeAction },
      { path: 'balances', element: <BalancesPage />, loader: balancesLoader },
      { path: 'requests', element: <MyRequestsPage />, loader: myRequestsLoader, action: myRequestsAction },
      { path: 'requests/pending', element: <PendingRequestsPage />, loader: pendingRequestsLoader, action: pendingRequestsAction },
      { path: 'requests/overview', element: <HolidayOverviewPage />, loader: holidayOverviewLoader },
      { path: 'transfers', element: <TransferPage />, loader: transferLoader, action: transferAction },
      { path: 'profile', element: <ProfilePage />, loader: profileLoader },
      { path: 'password', element: <PasswordPage />, action: passwordAction },
    ],
  },
]
