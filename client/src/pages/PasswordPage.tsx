// Change the logged-in user's own password.
import { Form, Link, useActionData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages } from '../api/index.ts'
import { PageTitle } from '../components/PageTitle.tsx'

export async function passwordAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  try {
    await api.api.postApiAuthPassword({
      oldPassword: String(form.get('oldPassword')),
      newPassword: String(form.get('newPassword')),
    })
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  return { errors: [], done: true }
}

export function PasswordPage() {
  const result = useActionData() as { errors: string[]; done?: boolean } | undefined
  // True while submitting: the button is disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <>
      <PageTitle text="Change password" />
      <h1>Change password</h1>
      {result?.done && <p role="status">Your password is changed</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}
      <Form method="post">
        <label>
          Old password <input name="oldPassword" type="password" autoComplete="current-password" required />
        </label>
        <label>
          New password <input name="newPassword" type="password" autoComplete="new-password" minLength={8} required />
        </label>
        <button type="submit" disabled={busy}>
          Save
        </button>
      </Form>
      <p>
        <Link to="/profile">← My profile</Link>
      </p>
    </>
  )
}
