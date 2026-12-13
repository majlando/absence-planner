import { Form, redirect, useActionData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, saveToken } from '../api/index.ts'

// Runs when the form is sent.
export async function loginAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  try {
    const response = await api.api.postApiAuthLogin({
      email: String(form.get('email')),
      password: String(form.get('password')),
    })
    saveToken(response.data.token)
  } catch (failed) {
    const wrongLogin = failed instanceof Response && failed.status === 401
    return { error: wrongLogin ? 'Wrong email or password' : 'Something went wrong' }
  }
  return redirect('/')
}

export function LoginPage() {
  const result = useActionData() as { error: string } | undefined
  // True while the login is being sent, so it can't be sent twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <main>
      <header>
        <strong className="brand">
          <img src="/favicon.svg" alt="" width="24" height="24" />
          Absence Planner
        </strong>
      </header>
      <h1>Log in</h1>
      {result && <p role="alert">{result.error}</p>}
      <Form method="post">
        <label>
          Email <input name="email" type="email" required />
        </label>
        <label>
          Password <input name="password" type="password" required />
        </label>
        <button type="submit" disabled={busy}>
          {busy ? 'Logging in…' : 'Log in'}
        </button>
      </Form>
    </main>
  )
}
