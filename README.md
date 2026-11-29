# Absence Planner

Holiday planning for Business Esbjerg.

- `api/` – .NET Web API in three layers: `Api` → `Business` → `Data` (linq2db, PostgreSQL)
- `client/` – React client
- `e2e/` – Playwright tests

## Running

```sh
cp .env.example .env
docker compose up --build
```

Client: http://localhost:8080 · Swagger: http://localhost:5000/swagger

Log in with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env`.

Demo data: set `SEED_DEMO_DATA=true` in `.env`. It adds `accounting@example.com`, `anna@example.com` and `bo@example.com`, all with the password `demo-password`.

## Development

```sh
docker compose up -d --build db api   # rerun after API changes
cd client && npm install && npm run dev   # http://localhost:5173
```

Regenerate the API client: `npm run gen:api` (API must be running).

Database changes: add a new SQL file to `api/Data/Migrations/` with the next number, e.g. `0002_employees.sql`. It runs on startup.

## Security policies

Login sets a cookie. Not logged in gives `401`, wrong role gives `403`.

| Endpoint | Access |
|---|---|
| `GET /api/health` | Anyone |
| `/swagger` (API docs) | Anyone |
| `POST /api/auth/login` | Anyone |
| `POST /api/auth/logout` | Logged in |
| `GET /api/auth/me` | Logged in |
| `POST /api/auth/password` (own password) | Logged in |
| `GET /api/users`, `GET /api/users/{id}` | Admin |
| `POST /api/users`, `PUT /api/users/{id}` | Admin |
| `GET /api/rules` | Admin |
| `GET /api/calendar/{year}` (days off) | Logged in |
| `POST /api/calendar/company-days`, `DELETE /api/calendar/company-days/{id}` | Admin |
| `GET /api/employees/{userId}` | Accounting, or the user themselves |
| `GET /api/employees`, `PUT /api/employees/{userId}` | Accounting |
| `POST /api/employees/{userId}/schedules`, `POST /api/employees/{userId}/salaries` | Accounting |
| Everything else | Logged in |

Roles: `Employee`, `Accounting`, `Admin`. Deactivated users are logged out and can't log in. Users whose role changes must log in again. An admin can't deactivate themselves or remove their own admin role.

## Current state

Users, roles, login and logout. Admins can create, edit and deactivate users. Everyone can change their own password.

Admins can see the holiday rules and manage company days off. Accounting can register employees with work schedules and salaries (API only so far).

## Testing strategy

TDD: write a failing test first, then the code to make it pass.

- Unit: `api/UnitTests`, `client` (`npm test`)
- Integration: `api/IntegrationTests` (needs Docker)
- E2E: `e2e` (against `docker compose`)
