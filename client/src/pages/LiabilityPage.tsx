import { Link, redirect, useLoaderData } from 'react-router'
import { api } from '../api/index.ts'
import type { LiabilityResponse } from '../api/ApiClient.ts'

// Only accounting and admins may see this page. Others are sent to the home page.
export async function liabilityLoader() {
  try {
    const response = await api.api.getApiLiability()
    return response.data
  } catch {
    return redirect('/')
  }
}

// An amount in Danish style, e.g. 30.000,00.
export function dkk(amount: number) {
  return amount.toLocaleString('da-DK', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

// What everyone's remaining holiday is worth in DKK: what we would owe if they left today.
export function LiabilityPage() {
  const liability = useLoaderData() as LiabilityResponse

  return (
    <>
      <h1>Holiday liability</h1>
      <p>Amounts in DKK, calculated from the salary in each holiday year and the share of holiday not taken.</p>
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Weeks 1–5</th>
            <th>Supplement</th>
            <th>Week 6</th>
            <th>Total</th>
          </tr>
        </thead>
        <tbody>
          {liability.employees.map((e) => (
            <tr key={e.userId}>
              <td>
                <Link to={`/employees/${e.userId}`}>{e.name}</Link>
              </td>
              <td>{dkk(e.weeks1To5)}</td>
              <td>{dkk(e.supplement)}</td>
              <td>{dkk(e.week6)}</td>
              <td>{dkk(e.total)}</td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <th colSpan={4}>Company total</th>
            <th>{dkk(liability.total)}</th>
          </tr>
        </tfoot>
      </table>
    </>
  )
}
