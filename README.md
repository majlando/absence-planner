<p align="center">
  <img src="client/public/favicon.svg" alt="" width="72">
</p>

<h1 align="center">Absence Planner</h1>

<p align="center">
  A holiday planner for Business Esbjerg.<br>
  Employees ask for holiday, and accounting approves it and keeps track of how much holiday everyone has left.
</p>

<p align="center">
  <a href="https://optaget.dk"><strong>Open the app</strong></a> ·
  <a href="https://optaget.dk/swagger"><strong>API docs (Swagger)</strong></a>
  <br><br>
  <a href="https://github.com/majlando/absence-planner/actions/workflows/ci.yml"><img src="https://github.com/majlando/absence-planner/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI"></a>
</p>

<details closed>
<summary><strong>Table of Contents</strong></summary>

1. [What it does](#what-it-does)
2. [Built with](#built-with)
3. [Screenshots](#screenshots)
4. [Run it locally](#run-it-locally)
   - [Demo users](#demo-users)
5. [How it works](#how-it-works)
6. [Where to find things](#where-to-find-things)
7. [Development](#development)
8. [Security](#security)
   - [Logging in](#logging-in)
   - [Passwords and secrets](#passwords-and-secrets)
   - [Roles](#roles)
   - [Who can call which endpoint](#who-can-call-which-endpoint)
   - [Why these choices](#why-these-choices)
   - [Try it yourself](#try-it-yourself)
9. [Testing](#testing)
10. [Sustainability](#sustainability)
11. [Workflow](#workflow)
    - [Project board](#project-board)
12. [Current state](#current-state)
    - [What works](#what-works)
    - [Known bugs](#known-bugs)
13. [Further work](#further-work)
    - [From the case, not built yet](#from-the-case-not-built-yet)
    - [Other ideas](#other-ideas)
14. [AI disclosure](#ai-disclosure)

</details>

## What it does

1. An **employee** clicks a day in a calendar and asks for holiday. Before sending, they see what it costs and how much they have left.
2. **Accounting** approves or rejects the request.
3. Everyone can see who is away and when, in a month overview.

Holiday is kept in **hours**. Each employee has two separate balances, both topped up every month:

| Balance | Earned | Comes from |
|---|---|---|
| **Weeks 1–5** | 2.08 days a month (25 days a year) | The Danish Holiday Act |
| **Week 6** | About 3 hours a month (37 hours a year) | An agreement Business Esbjerg follows |

A day off costs the hours the employee works that day, e.g. 7.5 hours on a Tuesday and 7 on a Friday. Weekends, public holidays and company days off cost nothing. The full rules are in [the case](docs/case.md).

## Built with

| Part | Tools |
|---|---|
| Client | React, TypeScript, React Router, Vite. The API client is generated with swagger-typescript-api |
| API | .NET 10 Web API, NSwag (Swagger), JWT login, Argon2id password hashing |
| Database | PostgreSQL, through linq2db |
| Tests | xUnit, Vitest, Playwright |
| Hosting | Docker Compose, nginx, Caddy (HTTPS), a Hetzner server, GitHub Actions (CI) |

## Screenshots

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>Home</strong><br>
      The hours you can use, and your holiday in a month calendar.<br><br>
      <img src="docs/images/screenshot-home.png" alt="Home page with the hours left and a month calendar">
    </td>
    <td width="50%" valign="top">
      <strong>Asking for holiday</strong><br>
      The cost and the balance afterwards show up before you send.<br><br>
      <img src="docs/images/screenshot-request.png" alt="The request form with the cost of one day">
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <strong>Holiday overview</strong><br>
      Everyone's holiday in a month, and how many are away each day.<br><br>
      <img src="docs/images/screenshot-overview.png" alt="Holiday overview with two approved holidays">
    </td>
    <td width="50%" valign="top">
      <strong>Pending requests</strong><br>
      Accounting approves or rejects requests.<br><br>
      <img src="docs/images/screenshot-pending.png" alt="Pending requests with Approve and Reject buttons">
    </td>
  </tr>
</table>

## Run it locally

> [!NOTE]
> You only need Docker.

1. Copy the settings file:

   ```sh
   cp .env.example .env
   ```

2. Open `.env` and replace the `change-me` values:

   | Setting | What it is |
   |---|---|
   | `POSTGRES_PASSWORD` | Password for the database |
   | `ADMIN_EMAIL`, `ADMIN_PASSWORD` | The first admin login, created when the API starts |
   | `SEED_DEMO_DATA` | `true` adds demo users and holiday |
   | `DEMO_PASSWORD` | Password for all demo users |
   | `JWT_SECRET` | Signs the login tokens. At least 32 random characters, e.g. from `openssl rand -hex 32` |

3. Start everything:

   ```sh
   docker compose up --build
   ```

4. Open http://localhost:8080 and log in with `ADMIN_EMAIL` / `ADMIN_PASSWORD`. Swagger is at http://localhost:5000/swagger.

To stop:

```sh
docker compose down      # stop, and keep the data
docker compose down -v   # stop, and delete the database
```

### Demo users

With `SEED_DEMO_DATA=true`, these logins are added, all with the password `DEMO_PASSWORD`:

| Login | Role | What's set up |
|---|---|---|
| `accounting@businessesbjerg.com` | Accounting | Requests waiting for a decision. Has no holiday of its own |
| `mette@businessesbjerg.com` | Employee | The accountant's own holiday. A week 6 request is waiting |
| `anne@businessesbjerg.com` | Employee | Approved holiday in two months |
| `lars@businessesbjerg.com` | Employee | Has asked to cancel approved holiday |
| `jens@businessesbjerg.com` | Employee | Part time (Monday–Thursday) from 2025. A holiday request and a transfer are waiting |
| `peter@businessesbjerg.com` | Employee | Has left the company, so earns no more holiday |

Mette, Anne, Lars and Jens also have holiday already taken.

> [!NOTE]
> The admin login isn't a demo user. It is always created from `ADMIN_EMAIL` and `ADMIN_PASSWORD` in `.env`.

## How it works

The system is **two separate apps**, a React client and a .NET API, plus a PostgreSQL database. Each runs in its own Docker container, and Docker Compose starts them together.

```mermaid
flowchart LR
    browser["Browser"] --> client["client<br/>nginx + React"]
    client -->|"/api and /swagger"| api["api<br/>.NET Web API"]
    api --> db[("db<br/>PostgreSQL")]
```

- **client:** nginx sends the React app to the browser and passes calls to `/api` and `/swagger` on to the API. That way the browser only talks to one address.
- **api:** checks who you are, validates the input (bad input gets `400` with the errors), applies the holiday rules and talks to the database.
- **db:** stores everything. Every ID is a GUID.

**In production** the same Docker Compose setup runs on a Hetzner server in the EU, with Caddy in front for HTTPS. Only ports 22, 80 and 443 are open, so the database can't be reached from the internet. To deploy a new version: `git pull`, then `docker compose up --build -d`.

## Where to find things

```
api/                  .NET Web API
  Api/                Endpoints, one file per area (e.g. RequestEndpoints.cs)
  Business/           Holiday rules and calculations (e.g. HolidayCalculator.cs)
  Data/               Database access (linq2db). The tables are in schema.sql
  UnitTests/          Fast tests of the rules
  IntegrationTests/   Tests of the endpoints against a real database
client/               React app (TypeScript)
  src/routes.tsx      All pages and their URLs (React Router)
  src/pages/          One file per page
  src/components/     Parts used on several pages
  src/api/            The API client. Generated, so don't edit it by hand
e2e/                  Browser tests (Playwright)
docs/                 The case, the requirements and the images in this README
```

| I want to… | Look in |
|---|---|
| Add or change an endpoint | `api/Api/*Endpoints.cs` |
| Change a holiday rule or calculation | `api/Business/` |
| Change a table | `api/Data/schema.sql` |
| Add a page | `client/src/pages/` and `client/src/routes.tsx` |

## Development

To work on the client with instant reload, run the database and API in Docker and the client yourself:

```sh
docker compose up -d --build db api          # rerun after changing the API
cd client && npm install && npm run dev       # http://localhost:5173
```

| Task | Command |
|---|---|
| Update the API client after changing the API | `cd client && npm run gen:api` (the API must be running) |
| Run the API tests | `dotnet test` (Docker must be running) |
| Run the client tests | `cd client && npm test` |
| Run the browser tests | Start everything with `docker compose up -d --build`, then `cd e2e && npm ci && npx playwright install chromium && npm test` |
| Start over with an empty database | `docker compose down -v` (deletes all local data) |

> [!IMPORTANT]
> **The database:** when the API starts, it runs `api/Data/schema.sql`, which creates any missing tables. It doesn't change tables that already exist, so after changing a table, start over with `docker compose down -v`.

## Security

### Logging in

1. You log in with email and password.
2. The API gives back a **JWT**: a signed token that says who you are and what role you have. It works for 8 hours.
3. The client keeps the token in `sessionStorage` (closing the tab logs you out) and sends it with every request as `Authorization: Bearer <token>`.
4. On every request, the API checks the token **and** looks the user up in the database, so a user who is deactivated or gets a new role is stopped at once.

No valid login gives `401 Unauthorized`. The wrong role gives `403 Forbidden`.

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

### Passwords and secrets

- Passwords are **hashed with Argon2id** and a random salt ([`Passwords.cs`](api/Business/Passwords.cs)). The password itself is never stored.
- After **5 wrong passwords** in a row, the login is locked for 15 minutes and returns `429` ([`LoginLimit.cs`](api/Business/LoginLimit.cs)).
- **No secrets in git.** Passwords and `JWT_SECRET` live in `.env`, which git ignores. `.env.example` only has placeholders, and CI makes new random ones for every run.
- In production, all traffic goes over **HTTPS**.

### Roles

Every user has one role:

| Role | Who | What they can do |
|---|---|---|
| **Employee** | Everyone who works at Business Esbjerg | Ask for holiday, withdraw it, ask to cancel approved holiday, ask to transfer up to 1 week to next year. See their own balance and profile, and everyone's holiday in the overview |
| **Accounting** | The accountant's extra login | Register employees and work schedules, see everyone's balances, add opening balances and corrections, approve or reject requests |
| **Admin** | The system owner's extra login | Everything Accounting can, plus: manage users, manage company days off, see the holiday rules |

A few extra rules:

- Everyone can change their own password.
- **Nobody can approve their own request** or change their own employment, schedule or balance.
- An admin can't deactivate themselves or remove their own admin role.

### Who can call which endpoint

Every endpoint needs a login, unless it is marked `AllowAnonymous` (the fallback policy in [`Program.cs`](api/Api/Program.cs)). The role for each endpoint is set where it is defined, in `api/Api/*Endpoints.cs`.

<details open>
<summary><strong>All endpoints</strong></summary>

| Endpoint | Who |
|---|---|
| `GET /api/health`, `POST /api/auth/login`, `/swagger` | Anyone |
| `GET /api/auth/me`, `POST /api/auth/password`, `GET /api/calendar/{year}` | Logged in |
| `POST /api/requests`, `POST /api/requests/check`, `GET /api/requests/mine`, `GET /api/requests?from=&to=`, `GET /api/requests/people?from=&to=` | Logged in |
| `POST /api/transfers`, `GET /api/transfers/mine` | Logged in |
| `POST /api/requests/{id}/withdraw`, `POST /api/requests/{id}/cancel` | The user who made the request |
| `GET /api/employees/{userId}`, `GET /api/balances/{userId}` | Accounting, Admin, or the user themselves |
| `GET /api/employees`, `GET /api/balances` | Accounting, Admin |
| `PUT /api/employees/{userId}`, `POST /api/employees/{userId}/schedules`, `POST /api/balances/{userId}/entries` | Accounting, Admin (not for themselves) |
| `GET /api/requests/pending`, `POST /api/requests/{id}/approve`, `POST /api/requests/{id}/reject` | Accounting, Admin (not their own) |
| `GET /api/transfers/pending`, `POST /api/transfers/{id}/approve`, `POST /api/transfers/{id}/reject` | Accounting, Admin (not their own) |
| `/api/users…`, `GET /api/rules`, `POST`/`DELETE /api/calendar/company-days…` | Admin |

</details>

[`SecurityTests.cs`](api/IntegrationTests/SecurityTests.cs) checks that only health and login are open to everyone, and that employees can't see each other's data.

### Why these choices

| Topic | I use | Instead of | Why |
|---|---|---|---|
| Password hash | Argon2id | PBKDF2, bcrypt | Slow and memory-hungry on purpose, so guessing passwords is hard, even with a graphics card |
| Login state | JWT | Cookie + server session | The client and API are separate apps. The same token works from the client, Swagger and the tests |
| Token storage | `sessionStorage` | `localStorage`, `HttpOnly` cookie | Closing the tab logs you out. An `HttpOnly` cookie can't be read by scripts, but then the API would need CSRF protection |
| User check | The database, on every request | Trusting the token until it expires | Deactivated users are stopped at once, for one database lookup per request |
| Password guessing | Lock for 15 minutes after 5 wrong | No limit, CAPTCHA | Stops guessing without bothering normal users |
| Transport | HTTPS (Caddy) | Plain HTTP | Passwords and tokens are encrypted on the network |

### Try it yourself

**In Swagger:** call `POST /api/auth/login`, copy the token and paste it in **Authorize**. Every call after that sends the token.

**With `curl`:** start everything with `SEED_DEMO_DATA=true` in `.env`, then:

```sh
# Without a token: 401 Unauthorized
curl -i http://localhost:8080/api/requests/mine

# Log in as Anne, an employee. The answer is {"token": "..."}
curl -X POST http://localhost:8080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email": "anne@businessesbjerg.com", "password": "your DEMO_PASSWORD"}'

# With the token: 200 OK and Anne's holiday requests
curl -i http://localhost:8080/api/requests/mine \
  -H "Authorization: Bearer <paste the token here>"

# Pending requests are only for Accounting and Admin: 403 Forbidden
curl -i http://localhost:8080/api/requests/pending \
  -H "Authorization: Bearer <paste the token here>"
```

## Testing

I use **TDD** (test-driven development): first write a test that fails, then write the code that makes it pass.

The tests follow the **testing pyramid**: many small, fast tests at the bottom, and a few slow, full tests at the top.

| Level | How many | Tool | What it checks |
|---|---|---|---|
| Unit | 19 (API) + 15 (client) | xUnit, Vitest | The rules: public holidays, holiday earned per month, what a request costs |
| Integration | 29 | xUnit + Testcontainers | The endpoints against a real PostgreSQL in Docker, including who may call them |
| E2E | 3 | Playwright | Whole flows in a browser: log in, register an employee, ask for and approve holiday |

**GitHub Actions** ([`ci.yml`](.github/workflows/ci.yml)) runs all tests on every pull request and every push to `main`. A pull request can't be merged until they pass.

## Sustainability

A smaller, faster page uses less energy and less data. I measured the login page with Lighthouse (mobile) before and after improving it in [#64](../../pull/64):

| | Lighthouse scores |
|---|---|
| **Before** | ![Lighthouse before: Performance 92, Accessibility 100, Best Practices 100, SEO 82](docs/images/lighthouse-before.png) |
| **After** | ![Lighthouse after: Performance 99, Accessibility 100, Best Practices 100, SEO 100](docs/images/lighthouse-after.png) |

| Measurement | Before | After | What it means |
|---|---|---|---|
| Page size | 342 KiB | 123 KiB | Data sent to the browser |
| First Contentful Paint | 2.6 s | 1.5 s | Until the first text or image shows |
| Largest Contentful Paint | 2.7 s | 1.7 s | Until the main content shows |
| Speed Index | 2.6 s | 1.5 s | How fast the page fills in |

What I changed:

- **Compression:** nginx sends JavaScript and CSS gzipped ([`nginx.conf`](client/nginx.conf)). This cut the page size by almost two thirds.
- **Caching:** built files have a hash in their name, so the browser can keep them for a year. A new version gets a new name, so users still get updates right away.
- **SEO:** a page description and a `robots.txt`.

## Workflow

Every change goes through the same steps:

1. **Issue:** one issue per task. Features have a user story, *"As a \<role>, I want to \<do something>, so that \<why>"*, and acceptance criteria. Big features are split into an API issue and a page issue, e.g. [#44](../../issues/44) and [#45](../../issues/45).
2. **Branch:** one branch per issue, named `<issue-number>-<few-words>`, e.g. `131-final-release`.
3. **Pull request:** into `main`, with `Closes #N` so the issue closes when it's merged. Nobody can push to `main` directly.
4. **Code review:** I work alone, so I review my own pull requests in the **Files changed** tab before merging. One was also approved by someone else: [#52](../../pull/52).

### Project board

The issues live on a **GitHub Project** Kanban board: Backlog → Ready → In progress → In review → Done.

A board with every issue doesn't fit on one screen, so each screenshot is filtered to the milestones being worked on at the time. That's why they don't show all the issues.

| When | Project board |
|---|---|
| **Halfway**<br>1 December 2026<br>`v0.4.0` | Balances done, requests started.<br>![The project board halfway](docs/images/board-halfway.png) |
| **At the end**<br>15 December 2026<br>`v1.2.0` | All milestones done, and every column except Done is empty.<br>![The project board at the end](docs/images/board-end.png) |

## Current state

Version `v1.2.0`. All milestones are done.

### What works

- Login with three roles. The admin manages users.
- Holiday is earned every month on both balances. Accounting registers employees, work schedules, opening balances and corrections.
- Asking for holiday shows the cost and the balance afterwards. Accounting approves or rejects.
- Employees can withdraw a pending request, ask to cancel approved holiday, and ask to move up to 1 week to next year.
- A printable month overview of everyone's holiday.
- Public holidays and company days off are free.

### Known bugs

- **Approved holiday isn't recalculated.** The cost is worked out once, when the holiday is approved. If the employee's schedule changes or the day becomes a company day off later, they are still charged the old hours. Accounting has to fix it by hand with a correction.
- **Anyone can lock someone else out.** Typing a wrong password 5 times locks the login for 15 minutes, so anyone who knows a colleague's email can lock them out. The lock also shows which emails have an account, and restarting the API forgets every lock.
- **Changing your password doesn't log you out elsewhere.** If you are logged in on another device, that login keeps working for up to 8 hours.

## Further work

### From [the case](docs/case.md), not built yet

- **Holiday debt:** borrow up to 1 week, paid back by 31 August.
- **Balance on a future date:** "how much could I take if I wait until December?"
- **Schedule changes:** keep the days left, not the hours left, when a work schedule changes.

### Other ideas

- Show holiday in days and weeks, not only hours.
- Password reset.
- Let the admin change rules from a start date.
- Other absence (sick days, courses, parental leave) and an overview by department.

## AI disclosure

I used AI as a tool throughout the project: **Anthropic's Claude Opus 5.5**. I have reviewed and tested what it produced, and I take responsibility for the final result.

| Used for | How |
|---|---|
| **Code** | Much of the code was generated with AI. The rest is code I wrote myself, or older code that I or others had written before. Every change went into `main` through a pull request that I reviewed. |
| **Feedback** | Reviews and feedback throughout the project, on both the code and the documentation. |
| **Brainstorming** | Brainstorming throughout the project, and all sorts of questions along the way. |
| **Text** | Parts of the documentation, issues, code comments and more. |
