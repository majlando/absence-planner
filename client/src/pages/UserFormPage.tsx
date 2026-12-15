// Create or edit a user login (admin only). The same page handles both /users/new and /users/:id.
import { Form, redirect, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs, type LoaderFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { UserResponse } from '../api/ApiClient.ts'
import { PageTitle } from '../components/PageTitle.tsx'

export async function userFormLoader({ params }: LoaderFunctionArgs) {
  if (!params.id) return null // a new user
  try {
    const response = await api.api.getApiUsers(params.id)
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

export async function userFormAction({ params, request }: ActionFunctionArgs) {
  const form = await request.formData()
  const email = String(form.get('email'))
  const role = String(form.get('role'))
  try {
    if (params.id) {
      await api.api.putApiUsers(params.id, { email, role, active: form.get('active') === 'on' })
    } else {
      await api.api.postApiUsers({ email, role, password: String(form.get('password')) })
    }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  return redirect('/users')
}

export function UserFormPage() {
  const user = useLoaderData() as UserResponse | null
  const result = useActionData() as { errors: string[] } | undefined
  // True while submitting: the button is disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <>
      <PageTitle text={user ? 'Edit user' : 'New user'} />
      <h1>{user ? 'Edit user' : 'New user'}</h1>
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}
      <Form method="post">
        <label>
          Email <input name="email" type="email" autoComplete="off" defaultValue={user?.email} required />
        </label>
        {!user && (
          <label>
            Password <input name="password" type="password" autoComplete="new-password" minLength={8} required />
          </label>
        )}
        <label>
          Role{' '}
          <select name="role" defaultValue={user?.role ?? 'Employee'}>
            <option>Employee</option>
            <option>Accounting</option>
            <option>Admin</option>
          </select>
        </label>
        {user && (
          <label>
            <input name="active" type="checkbox" defaultChecked={user.active} /> Active
          </label>
        )}
        <button type="submit" disabled={busy}>
          Save
        </button>
      </Form>
    </>
  )
}
