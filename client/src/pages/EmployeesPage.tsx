import { Link, redirect, useLoaderData } from 'react-router'
import { api } from '../api/index.ts'
import type { EmployeeResponse } from '../api/ApiClient.ts'

// Only accounting and admins may see this page. Others are sent to the home page.
export async function employeesLoader() {
  try {
    const response = await api.api.getApiEmployeesAll()
    return response.data
  } catch {
    return redirect('/')
  }
}

// All users. Users without employment details have an empty name.
export function EmployeesPage() {
  const employees = useLoaderData() as EmployeeResponse[]

  return (
    <>
      <h1>Employees</h1>
      <table>
        <thead>
          <tr>
            <th>Email</th>
            <th>Name</th>
            <th>Start date</th>
            <th>End date</th>
          </tr>
        </thead>
        <tbody>
          {employees.map((employee) => (
            <tr key={employee.userId}>
              <td>
                <Link to={`/employees/${employee.userId}`}>{employee.email}</Link>
              </td>
              <td>{employee.name ?? 'No employment registered'}</td>
              <td>{employee.startDate}</td>
              <td>{employee.endDate}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}
