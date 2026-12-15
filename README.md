# Absence Planner

Holiday planning for Business Esbjerg. Employees request holiday; accounting approves it and keeps track of everyone's balance.

**Live:** https://optaget.dk · **API docs (Swagger):** https://optaget.dk/swagger

- `api/` – .NET Web API in three layers: `Api` → `Business` → `Data` (linq2db, PostgreSQL)
- `client/` – React client: `src/pages` (one file per page), `src/components` (shared parts), `src/api` (the generated API client)
- `e2e/` – Playwright tests
- `docs/` – [the case](docs/case.md) and [the tech stack requirements](docs/tech-stack.md)

**Contents:** [How it works](#how-it-works) · [Screenshots](#screenshots) · [Running](#running) · [Development](#development) · [Security policies](#security-policies) · [Current state](#current-state) · [Testing strategy](#testing-strategy) · [Code reviews](#code-reviews) · [GitHub Project board](#github-project-board) · [Sustainability](#sustainability) · [Further work](#further-work)

## How it works

The system is two separate apps, the client and the API, plus a database. Each runs in its own Docker container, started together with Docker Compose.

```mermaid
flowchart LR
    subgraph server["Hetzner server (EU)"]
        caddy["Caddy<br/>HTTPS"]
        subgraph compose["Docker Compose"]
            client["client<br/>nginx with the React files"]
            api["api<br/>.NET Web API"]
            db[("db<br/>PostgreSQL")]
        end
    end
    browser["Browser"] -->|"https://optaget.dk"| caddy
    caddy --> client
    client -->|"/api and /swagger"| api
    api --> db
```

nginx sends the React files to the browser and passes `/api` and `/swagger` on to the API, so the browser only talks to one address. Locally it works the same way, without Caddy: http://localhost:8080.

## Screenshots

With the demo data.

**Home:** the hours an employee can use now, and their own holiday in a month calendar.

![Home page with the hours left and a month calendar](docs/images/screenshot-home.png)

**Requesting holiday:** click a day in the calendar. The cost and the balance afterwards show up before the request is sent.

![The request form with the cost of one day](docs/images/screenshot-request.png)

**Holiday overview:** everyone's holiday in a month, and how many are away each day.

![Holiday overview with two approved holidays](docs/images/screenshot-overview.png)

**Pending requests:** accounting approves or rejects holiday, cancellations and transfers.

![Pending requests with Approve and Reject buttons](docs/images/screenshot-pending.png)

## Running

```sh
cp .env.example .env
docker compose up --build
```

Client: http://localhost:8080 · Swagger: http://localhost:5000/swagger · Log in with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env`.

Demo data: set `SEED_DEMO_DATA=true` in `.env`. All demo users get the password `DEMO_PASSWORD` from `.env`. Like at Business Esbjerg, every person has their own login, and the accountant and the system owner have an extra login for that role:

| Login | Who |
|---|---|
| `anne@businessesbjerg.com` | Anne Jensen, employee |
| `jens@businessesbjerg.com` | Jens Pedersen, employee, part time |
| `peter@businessesbjerg.com` | Peter Christensen, has left the company |
| `mette@businessesbjerg.com` | Mette Hansen, the accountant, as an employee |
| `lars@businessesbjerg.com` | Lars Nielsen, the system owner, as an employee |
| `accounting@businessesbjerg.com` | The accountant login (Accounting) |
| `ADMIN_EMAIL` from `.env` | The system owner login (Admin) |

## Development

```sh
docker compose up -d --build db api        # rerun after API changes
cd client && npm install && npm run dev   # http://localhost:5173
```

- Regenerate the API client: `npm run gen:api` (the API must be running).
- Database: all tables are in `api/Data/schema.sql`. It runs when the API starts and only creates tables that don't exist yet. After changing a table, reset the local database with `docker compose down -v` (this deletes all local data).
- The live system runs on a Hetzner server in the EU with the same Docker Compose setup, behind Caddy (HTTPS). Only ports 22, 80 and 443 are open, and the database can't be reached from the internet. To update it: `git pull`, then `docker compose up --build -d`.

## Security policies

Every user has one role. Logging in gives a token (JWT) that works for 8 hours ([`Tokens.cs`](api/Api/Tokens.cs)). The client keeps it in `sessionStorage` (closing the tab logs you out) and sends it as `Authorization: Bearer ...` ([`client/src/api/index.ts`](client/src/api/index.ts)). A request without a valid login gets `401`; the wrong role gets `403`.

The API checks the user in the database on every request, so a deactivated user, or one with a new role or email, is stopped at once (`CheckUserAsync` in [`AuthEndpoints.cs`](api/Api/AuthEndpoints.cs)). Passwords are hashed with Argon2id ([`Passwords.cs`](api/Business/Passwords.cs)). After 5 wrong passwords in a row, the login is locked for 15 minutes (`429`, [`LoginLimit.cs`](api/Business/LoginLimit.cs)).

In Swagger, log in with `POST /api/auth/login` and paste the token in **Authorize**.

### Roles

| Role | Can |
|---|---|
| **Employee** | Request and withdraw their own holiday, ask to cancel approved holiday, ask to transfer up to 1 week to the next holiday year, see their own balances and profile, see everyone's holiday in the overview |
| **Accounting** | The accountant login. Register employees and work schedules, see everyone's balances, add opening balances and corrections, approve or reject requests, see the overview |
| **Admin** | The system owner login. Everything Accounting can, plus: manage users, see the holiday rules, manage company days off |

Everyone can change their own password. Nobody can approve their own request or change their own employment, schedule or balance. An admin can't deactivate themselves or remove their own admin role.

### API endpoints

| Endpoint | Access |
|---|---|
| `GET /api/health`, `POST /api/auth/login`, `/swagger` | Anyone |
| `GET /api/auth/me`, `POST /api/auth/password`, `GET /api/calendar/{year}` | Logged in |
| `POST /api/requests`, `POST /api/requests/check`, `GET /api/requests/mine`, `GET /api/requests?from=&to=`, `GET /api/requests/people?from=&to=` | Logged in |
| `POST /api/transfers`, `GET /api/transfers/mine` | Logged in |
| `POST /api/requests/{id}/withdraw`, `POST /api/requests/{id}/cancel` | The user who made the request |
| `GET /api/employees/{userId}`, `GET /api/balances/{userId}` | Accounting, Admin, or the user themselves |
| `GET /api/employees`, `GET /api/balances` | Accounting, Admin |
| `PUT /api/employees/{userId}`, `POST /api/employees/{userId}/schedules`, `POST /api/balances/{userId}/entries` | Accounting, Admin (not their own) |
| `GET /api/requests/pending`, `POST /api/requests/{id}/approve`, `POST /api/requests/{id}/reject` | Accounting, Admin (not their own) |
| `GET /api/transfers/pending`, `POST /api/transfers/{id}/approve`, `POST /api/transfers/{id}/reject` | Accounting, Admin (not their own) |
| `/api/users…`, `GET /api/rules`, `POST`/`DELETE /api/calendar/company-days…` | Admin |

Every endpoint requires login unless it is marked `AllowAnonymous` (the fallback policy in [`Program.cs`](api/Api/Program.cs)). A test checks that only health and login are open to everyone, and that employees can't see each other's data ([`SecurityTests.cs`](api/IntegrationTests/SecurityTests.cs)).

### Login flow

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as Database
    C->>A: POST /api/auth/login (email + password)
    A->>A: Locked after 5 wrong passwords? Then 429
    A->>D: Find the user
    A->>A: Check the password against the Argon2id hash
    A-->>C: JWT (user id, email and role, signed with JWT_SECRET)
    C->>C: Keep the token in sessionStorage
    C->>A: GET /api/requests/mine + "Authorization: Bearer <token>"
    A->>A: Check the signature and that the token hasn't expired
    A->>D: Is the user still active, with the same role and email?
    A->>A: Check the role
    A-->>C: The user's holiday requests
```

### Alternatives

| Topic | We use | Instead of | Why |
|---|---|---|---|
| Password hash | Argon2id | PBKDF2, bcrypt | Slow and memory-hungry on purpose, so guessing passwords is hard, even with a graphics card |
| Login state | JWT | Cookie + server session | Client and API are separate apps. The same token works from the client, Swagger and the tests |
| Token storage | `sessionStorage` | `localStorage`, `HttpOnly` cookie | Closing the tab logs you out. An `HttpOnly` cookie can't be read by scripts, but then the API needs CSRF protection |
| User check | The database, every request | Trust the token until it expires | Deactivated users are stopped at once, for one database lookup per request |
| Password guessing | Lock for 15 minutes after 5 wrong | No limit, CAPTCHA | Stops guessing without bothering normal users. Kept in memory (a restart forgets it). Someone who knows a colleague's email can lock them out, and the `429` shows that an email exists |
| Transport | HTTPS (Caddy) | Plain HTTP | Passwords and tokens are encrypted on the network |

### Secrets

No secrets in git: passwords and `JWT_SECRET` (at least 32 random characters, e.g. `openssl rand -hex 32`) live in `.env`, which git ignores. `.env.example` only has placeholders, and CI makes new random ones for every run. On a real system, use a strong `DEMO_PASSWORD` or keep `SEED_DEMO_DATA` off.

## Current state

Version `v1.2.0`. Milestones M0–M11 are done.

### What works

- **Login** with three roles: Employee, Accounting and Admin. The admin manages users
- **Holiday balances:** holiday is earned every month, in hours, per account (weeks 1–5 and week 6) and holiday year. Accounting registers employees, work schedules (hours Monday–Friday), opening balances and corrections
- **Requesting holiday:** on the home page, click a day in the calendar. The cost, any warnings and the balance afterwards show up before the request is sent
- **Deciding:** accounting approves or rejects requests on "Pending requests". The employee can withdraw a pending request, or ask to cancel approved holiday before it starts
- **Transfer:** ask to move up to 1 week of weeks 1–5 holiday to the next holiday year (built for the future, as [the clarifications](docs/case.md) ask)
- **Holiday overview:** everyone's pending and approved holiday in a month, as bars, with how many are away each day, like the old system's "Månedsoversigt". It can be printed
- **Calendar:** Danish public holidays (calculated for 2000–2100), and company days off added by the admin. Days off cost no holiday
- **Rules** (holiday earned per month, summer holiday, notice) in plain words for the admin
- **Easy and safe to use:** Business Esbjerg's colours, dates day first (15-02-2027), "Are you sure?" before anything that can't be undone, and it works on a phone
- **No money:** the system only keeps track of time. Payroll handles salaries and holiday pay

### Known bugs

Approved holiday keeps the hours it cost when it was approved. A company day off or a new work schedule added later doesn't change it. Accounting can fix it with a correction.

## Testing strategy

We use **TDD**: write a failing test first, then the code that makes it pass. We follow the **testing pyramid** and keep the number of tests small: enough to cover the most important parts at each level.

| Test | How many | What it checks | Run |
|---|---|---|---|
| Unit | 19 in `api/UnitTests`, 15 in `client` | Calculations and rules, e.g. public holidays, holiday earned per month, the rules for a request | `dotnet test`, `npm test` in `client` |
| Integration | 29 in `api/IntegrationTests` | Endpoints against a real database, including `401`, `403` and that employees can't see each other's data | `dotnet test` (Docker must be running) |
| E2E | 3 in `e2e` | Main flows in a browser: log in, register an employee, request and approve holiday | `docker compose up -d --build`, then in `e2e`: `npm ci`, `npx playwright install chromium` and `npm test`. It logs in with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env` |

All tests run on every pull request and every push to `main` (GitHub Actions), and a pull request can't be merged until they pass.

## Code reviews

Every change goes into `main` through a pull request; nobody can push to `main` directly. We work alone, so we review our own pull requests in the **Files changed** tab before merging. One was also approved by someone else: [#52](../../pull/52).

## GitHub Project board

Each issue that gives a user something has a user story and acceptance criteria: *As a \<role>, I want to \<do something>, so that \<why it matters>.* Big stories are split into an API issue and a page issue, e.g. [#44](../../issues/44) and [#45](../../issues/45). Technical issues have a short goal instead.

### Halfway

1 December 2026, after M4 Balances (`v0.4.0`): M3 and M4 done, M5 Requests started.

![Board halfway](docs/images/board-halfway.png)

### At the end

15 December 2026, after M11 Final Touches (`v1.2.0`): the last two milestones, M10 and M11, are done. Every column except Done is empty.

![Board at the end](docs/images/board-end.png)

## Sustainability

We measured the login page with [Lighthouse](https://developer.chrome.com/docs/lighthouse) (version 12, mobile) on the Docker build. A faster, lighter page uses less energy.

| | Before | After | Now (`v1.2.0`) |
|---|---|---|---|
| Performance | 92 | 99 | 99 |
| Accessibility | 100 | 100 | 100 |
| Best practices | 100 | 100 | 100 |
| SEO | 82 | 100 | 100 |
| Page size | 342 KiB | 123 KiB | 130 KiB |
| Largest Contentful Paint | 2.7 s | 1.7 s | 1.8 s |

From "Before" to "After":

- **Compression:** nginx sends JavaScript and CSS gzipped (`client/nginx.conf`). This removed most of the page size
- **Caching:** built files have a hash in their name, so the browser keeps them for a year. The browser always revalidates `index.html`, so users get new versions right away
- **Meta description** in `client/index.html`, and a **`robots.txt`**

"Now" is a bit bigger, because the app has more features and all pages are in one JavaScript file.

## Further work

What we would build with more time:

- **Holiday debt:** borrow up to 1 week of weeks 1–5 holiday, as long as the balance is 0 or more on 31 August
- **Days next to hours:** show holiday in days and weeks too, and keep the days left the same when a work schedule changes
- **Balance on a future date:** "how much could I take if I wait until December?"
- **More help for accounting:** show the hours left afterwards and who else is away, next to each pending request
- **Change rules from the page:** the admin adds a new value from a start date
- **Other absence and departments:** sick days, courses and parental leave, and the overview grouped by department, like the old system
- **Leaving the company:** list the hours that payroll must pay out
- **Smaller pages:** split the JavaScript per page, so the login page loads less code
- **Single sign-on** with the company's own login
- **Password reset:** the admin can't set a new password for a user who has forgotten theirs
- **End other sessions on a password change:** today, a token from before the change keeps working until it expires (at most 8 hours)
