// The admin's Users page: a list of all logins.
import { Link, useLoaderData } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { UserResponse } from '../api/ApiClient.ts'
import { PageTitle } from '../components/PageTitle.tsx'

// Only admins may see this page. Others are sent to the home page.
export async function usersLoader() {
  try {
    const response = await api.api.getApiUsersAll()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

export function UsersPage() {
  const users = useLoaderData() as UserResponse[]

  return (
    <>
      <PageTitle text="Users" />
      <h1>Users</h1>
      <Link to="/users/new">New user</Link>
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th>Email</th>
              <th>Role</th>
              <th>Active</th>
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>
                  <Link to={`/users/${user.id}`}>{user.email}</Link>
                </td>
                <td>{user.role}</td>
                <td>{user.active ? 'Yes' : 'No'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
