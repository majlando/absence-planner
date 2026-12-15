// Employee list for accounting and admins. Click a name to see details and edit them.
import { Link, useLoaderData } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { EmployeeResponse } from '../api/ApiClient.ts'
import { formatDate } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

// Only accounting and admins may see this page. Others are sent to the home page.
export async function employeesLoader() {
  try {
    const response = await api.api.getApiEmployeesAll()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

// All employee logins. Those without employment details get a link to register them.
export function EmployeesPage() {
  const employees = useLoaderData() as EmployeeResponse[]

  return (
    <>
      <PageTitle text="Employees" />
      <h1>Employees</h1>
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Email</th>
              <th>Start date</th>
              <th>End date</th>
            </tr>
          </thead>
          <tbody>
            {employees.map((employee) => (
              <tr key={employee.userId}>
                <td>
                  <Link to={`/employees/${employee.userId}`}>{employee.name ?? 'Register employment'}</Link>
                </td>
                <td>{employee.email}</td>
                <td>{formatDate(employee.startDate)}</td>
                <td>{formatDate(employee.endDate)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
