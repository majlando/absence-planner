// The admin's Rules page: the holiday rules and their history. Read-only:
// a new value is added as a row with a new start date in api/Data/schema.sql.
import { useLoaderData } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { RuleResponse } from '../api/ApiClient.ts'
import { formatDate, today } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

// Only admins may see this page. Others are sent to the home page.
export async function rulesLoader() {
  try {
    const response = await api.api.getApiRules()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

// Sorts the rules by name, newest start date first.
// For each name, the first row that has started (start date is today or before) is the current value.
function sortRules(rules: RuleResponse[], today: string) {
  const sorted = [...rules].sort((a, b) => a.name.localeCompare(b.name) || b.startDate.localeCompare(a.startDate))
  const found: string[] = []
  return sorted.map((rule) => {
    const current = rule.startDate <= today && !found.includes(rule.name)
    if (current) found.push(rule.name)
    return { ...rule, current }
  })
}

export function RulesPage() {
  const rules = useLoaderData() as RuleResponse[]

  return (
    <>
      <PageTitle text="Rules" />
      <h1>Rules</h1>
      <p>A changed rule gets a new row with a new start date. Old rows are kept as history.</p>
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th>Rule</th>
              <th>Value</th>
              <th>Start date</th>
              <th>Current</th>
              <th>What it means</th>
            </tr>
          </thead>
          <tbody>
            {sortRules(rules, today()).map((rule) => (
              <tr key={rule.id}>
                <td>{rule.label}</td>
                <td>
                  {/* "1 month", not "1 months" */}
                  {rule.value} {rule.value === 1 ? rule.unit.replace(/s$/, '') : rule.unit}
                </td>
                <td>{formatDate(rule.startDate)}</td>
                <td>{rule.current ? 'Yes' : ''}</td>
                <td className="wrap">{rule.explanation}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
