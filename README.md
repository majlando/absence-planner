# Absence Planner

Holiday planning for Business Esbjerg. Employees apply for holiday, and accounting approves it and keeps track of everyone's holiday.

- `api/` – .NET Web API in three layers: `Api` → `Business` → `Data` (linq2db, PostgreSQL)
- `client/` – React client: `src/pages` (one file per page), `src/components` (shared parts), `src/api` (generated API client)
- `e2e/` – Playwright tests

## Screenshots

With the demo data (see [Running](#running)).

The home page of an employee: the hours they can use now, and their own holiday in a month calendar.

![Home page with the hours left and a month calendar](docs/images/screenshot-home.png)

Requesting holiday: click a day in the calendar. The cost and the balance afterwards show up under it, before the request is sent.

![The request form with the cost of one day](docs/images/screenshot-request.png)

The holiday overview: everyone's holiday in a month, and how many are away each day.

![Holiday overview for February 2027 with two approved holidays](docs/images/screenshot-overview.png)

Pending requests: accounting approves or rejects holiday, requests to cancel holiday, and transfers.

![Pending requests with Approve and Reject buttons](docs/images/screenshot-pending.png)

An employee's page, for accounting: employment details, work schedules (here from full time to 30 hours a week), and holiday balances with opening balances and corrections.

![Employee page with employment details, work schedules and holiday balances](docs/images/screenshot-employee.png)

On a phone:

![The home page on a phone](docs/images/screenshot-phone.png)

## Running

```sh
cp .env.example .env
docker compose up --build
```

Client: http://localhost:8080 · Swagger: http://localhost:5000/swagger

Log in with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env`.

Demo data: set `SEED_DEMO_DATA=true` in `.env`. All demo users get the password from `DEMO_PASSWORD` in `.env`. Like at Business Esbjerg, every person logs in with their own email, and the accountant and the system owner have a separate login for that role:

| Login | Who |
|---|---|
| `mette@businessesbjerg.com` | Mette Hansen, the accountant |
| `lars@businessesbjerg.com` | Lars Nielsen, the system owner |
| `anne@businessesbjerg.com` | Anne Jensen |
| `jens@businessesbjerg.com` | Jens Pedersen, part time |
| `peter@businessesbjerg.com` | Peter Christensen, has left the company |
| `accounting@businessesbjerg.com` | The accountant login (Accounting) |
| `ADMIN_EMAIL` from `.env` | The system owner login (Admin) |

## Deployed system

Client: https://optaget.dk · Swagger: https://optaget.dk/swagger

It runs on a Hetzner server in the EU, with the same Docker Compose setup as above. Caddy in front of it handles HTTPS. Only ports 22, 80 and 443 are open.

The PostgreSQL database runs on the same server, in its own Docker container. It can't be reached from the internet.

To update the server: `git pull`, then `docker compose up --build -d`.

## Development

```sh
docker compose up -d --build db api   # rerun after API changes
cd client && npm install && npm run dev   # http://localhost:5173
```

Regenerate the API client: `npm run gen:api` (API must be running).

Database: all tables are in `api/Data/schema.sql`. It runs when the API starts and only makes the tables that aren't there yet. After changing a table, reset the local database with `docker compose down -v`.

## Security policies

Every user has one role. Login gives a token (JWT) that works for 8 hours (a work day). The client keeps it in `sessionStorage` and sends it as `Authorization: Bearer ...`, so closing the tab logs you out. Not logged in gives `401`, wrong role gives `403`.

The API checks the user in the database on every request, so a deactivated user, or a user with a new role or email, is stopped at once. Passwords are hashed with Argon2id. Older hashes still work and get an Argon2id hash at the next login. After 5 wrong passwords in a row, the user can't log in for 15 minutes (`429`).

In Swagger, log in with `POST /api/auth/login`, then paste the token in **Authorize**.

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

| Topic | We use | Alternative | Why |
|---|---|---|---|
| Password hash | Argon2id | PBKDF2 or bcrypt | Argon2id is slow and uses a lot of memory on purpose, so guessing passwords is hard, even with a graphics card. |
| Login state | JWT | Cookie with a server-side session | The client and the API are two separate apps. The same token works from the client, Swagger and the tests. |
| Where the token is kept | `sessionStorage` | `localStorage` or an `HttpOnly` cookie | Closing the tab logs you out. An `HttpOnly` cookie can't be read by JavaScript, but then the API needs protection against CSRF. |
| Checking the user | The database, on every request | Trust the token until it expires | A deactivated user, or one with a new role, is stopped at once. It costs one database lookup per request. |
| Password guessing | Locked for 15 minutes after 5 wrong passwords | No limit, or a CAPTCHA | Stops guessing without bothering normal users. It is kept in memory, so restarting the API forgets it. The lock is per user, so someone who knows a colleague's email can lock them out for 15 minutes. |
| Transport | HTTPS (Caddy) | Plain HTTP | HTTPS encrypts passwords and tokens on the network. Caddy gets the certificate by itself. |

### Roles

| Role | Can |
|---|---|
| **Employee** | Change own password, see "My profile" and own holiday balances, make and withdraw own holiday requests, ask to cancel approved holiday, ask to transfer up to 1 week to the next holiday year, see everyone's holiday in a month overview |
| **Accounting** | The accountant login. Change own password and see everyone's holiday in a month overview, plus: see all employees and register their start date and work schedule, see everyone's balances, add opening balances and corrections, approve or reject holiday requests |
| **Admin** | The system owner login. Same as Accounting, plus: manage users, see the holiday rules and manage company days off |

The clarifications say the accountant only approves and rejects holiday. Here accounting also registers employees, work schedules and balance corrections, because someone has to, and the clarifications let accounting change schedules.

Deactivated users are logged out and can't log in. Users whose role or email changes must log in again. An admin can't deactivate themselves or remove their own admin role. Nobody can approve or reject their own holiday request, or change their own employment details, work schedule or holiday balance.

### Pages

| Page | Who |
|---|---|
| Home, Holiday overview, My profile, Change password | Everyone logged in |
| My requests, Transfer holiday | Employee |
| Users, Rules, Calendar | Admin |
| Employees, Balances, Pending requests | Accounting, Admin |

### API endpoints

| Endpoint | Access |
|---|---|
| `GET /api/health` | Anyone |
| `/swagger` (API docs) | Anyone |
| `POST /api/auth/login` | Anyone |
| `GET /api/auth/me` | Logged in |
| `POST /api/auth/password` (own password) | Logged in |
| `GET /api/users`, `GET /api/users/{id}` | Admin |
| `POST /api/users`, `PUT /api/users/{id}` | Admin |
| `GET /api/rules` | Admin |
| `GET /api/calendar/{year}` (days off) | Logged in |
| `POST /api/calendar/company-days`, `DELETE /api/calendar/company-days/{id}` | Admin |
| `GET /api/employees/{userId}` | Accounting, Admin, or the user themselves |
| `GET /api/employees` | Accounting, Admin |
| `PUT /api/employees/{userId}` | Accounting, Admin (not their own) |
| `POST /api/employees/{userId}/schedules` | Accounting, Admin (not their own) |
| `GET /api/balances/{userId}` | Accounting, Admin, or the user themselves |
| `GET /api/balances` | Accounting, Admin |
| `POST /api/balances/{userId}/entries` | Accounting, Admin (not their own) |
| `POST /api/requests/check`, `POST /api/requests`, `GET /api/requests/mine`, `GET /api/requests?from=&to=`, `GET /api/requests/people?from=&to=` (overview: names and dates only) | Logged in |
| `POST /api/requests/{id}/withdraw`, `POST /api/requests/{id}/cancel` | The user who made the request |
| `POST /api/transfers`, `GET /api/transfers/mine` | Logged in |
| `GET /api/transfers/pending`, `POST /api/transfers/{id}/approve`, `POST /api/transfers/{id}/reject` | Accounting, Admin (not their own transfer) |
| `GET /api/requests/pending`, `POST /api/requests/{id}/approve`, `POST /api/requests/{id}/reject` | Accounting, Admin (not their own request) |
| Everything else | Logged in |

A test checks that only health and login are open to everyone (`SecurityTests`).

### Secrets

- No secrets in git. Passwords live in `.env`, which git ignores. `.env.example` only has placeholders.
- CI makes new random passwords for every run.
- Demo users get `DEMO_PASSWORD` from `.env`. Use a strong one, or keep `SEED_DEMO_DATA` off, on a real system.
- `JWT_SECRET` in `.env` signs the login tokens. It must be at least 32 random characters (`openssl rand -hex 32`).

## Current state

Version `v1.2.0`. Milestones M0–M11 are done. Ideas for later are under [Further work](#further-work).

### What works

- Log in and log out, with three roles: Employee, Accounting and Admin
- Admin: create, edit and deactivate users
- Everyone: change their own password
- Admin: see the holiday rules in plain words (holiday earned per month, what counts as summer holiday, the notice for requests), and add or remove company days off. Danish public holidays are calculated for any year
- Accounting: register employees with start date, work schedule (hours Monday–Friday). Changing the start or end date, or adding a schedule that starts in the past, calculates the earned holiday again
- Employees: see their own details on "My profile"
- Holiday balances: holiday is earned each month, shown in hours per account and holiday year. Everyone sees their own on the home page, accounting sees everyone's on "Balances"
- My calendar: on the home page, the employee's own holiday in a month calendar (Monday–Sunday), like the old system's "Fraværsregistrering". Clicking a free day (from today on) fills in the request form under the calendar
- Accounting: add opening balances and corrections
- Holiday requests: employees request holiday on the home page, under the calendar. The cost, any warnings and the balance afterwards show up while the dates are filled in, before the request is sent. "My requests" lists all their requests, and pending ones can be withdrawn there. Accounting approves or rejects them on "Pending requests", where each name links to the employee's page
- Accounting and admin: the home page shows how many requests wait for a decision
- Cancel approved holiday: the employee asks on "My requests" (only before the holiday starts), and accounting chooses "Cancel holiday" or "Keep holiday" on "Pending requests". Cancelling gives the hours back. This also covers illness before a holiday
- Transfer the 5th week: the employee asks on "Transfer holiday" to move up to 1 week of weeks 1–5 holiday to the next holiday year, and accounting approves or rejects it on "Pending requests". Business Esbjerg doesn't allow this today, but it is built for the future, as the clarifications ask
- Holiday overview: everyone sees every employee's pending and approved holiday in a month view (names and dates only), and how many are away each day, like the old system's "Månedsoversigt". A button for each month of the holiday year (September–August)
- Weekends, public holidays and company days off are grey in the calendar and the overview. The calendar shows the name of the day (e.g. "Christmas Day"), the overview on hover
- Easy to read: the home page starts with the hours you can use now, holiday years are shown as "Sep 2025 – Aug 2026", dates the Danish way, day first (15-02-2027), the account choice shows the hours left, statuses are coloured labels, and each page has its own title in the browser tab
- Safe to click: Withdraw, Cancel, Reject and Remove ask "Are you sure?" first, in a box in the app's own style, Approve, Reject, Withdraw and Cancel show what was done, buttons can't be clicked again while a form is being sent, and a thin line at the top shows that a page is loading
- The look uses Business Esbjerg's colours (businessesbjerg.com): a navy bar at the top with the menu, terracotta for the main buttons, and big numbers with a thick coloured line, like their tiles. The layout of the calendar and the overview follows the old system
- Works on a phone: fields wrap, and wide tables scroll sideways instead of the whole page
- Holiday is shown as bars, like a Gantt chart: approved holiday is a navy bar, pending holiday an ochre bar, a bar carries on (lighter) over weekends and days off inside the holiday, and today is marked in terracotta. The overview can be printed (landscape)
- No money: the system only keeps track of time. Salaries and holiday pay are handled by the payroll system (the DKK holiday liability from `v0.6.0` was removed)

### Known bugs

Approved holiday keeps the hours it cost when it was approved. A company day off or a new work schedule added later doesn't change it. Accounting can fix it with a correction.

## Testing strategy

We use **TDD** (test-driven development): write a failing test first, then the code that makes it pass.

We follow the **testing pyramid**: many fast unit tests, fewer integration tests and a few slow E2E tests: 33 unit tests (19 in the API, 14 in the client), 28 integration tests and 3 E2E tests. We keep the tests few: enough to show each kind of test on the most important parts. Each test has `// Arrange`, `// Act` and `// Assert` comments where it makes sense.

| Test | What it checks | Where | Run |
|---|---|---|---|
| Unit | Calculations and rules without a database (e.g. public holidays, holiday earned in a month, the rules for a request) | `api/UnitTests`, `client` | `dotnet test`, `cd client` → `npm test` |
| Integration | Endpoints against a real database, including `401`, `403` and that an employee can't see other employees' data | `api/IntegrationTests` (needs Docker) | `dotnet test` |
| E2E | Main flows in a real browser: log in, register an employee, request and approve holiday | `e2e` | `docker compose up -d --build` → `cd e2e` → `npm test` |

All tests run on every pull request (GitHub Actions). A pull request can't be merged until they pass.

## Code reviews

Every change goes into `main` through a pull request. Nobody can push straight to `main`.

We work alone, so we review our own pull requests. Before merging, we read the **Files changed** tab and fix anything that looks wrong. The tests must also pass first (see above).

One pull request was also approved by someone else: [#52 Add holiday requests API](../../pull/52).

## GitHub Project board

How the board looked during the project.

### Issues and user stories

Each issue that gives a user something has a user story and acceptance criteria:

> As a \<role>, I want to \<do something>, so that \<why it matters>.

Big stories are split into an API issue and a page issue with the same story, e.g. [#44 Holiday requests API](../../issues/44) and [#45 Holiday request pages](../../issues/45). Technical issues (setup, migrations, the holiday calculation) have a short goal instead of a story.

### Halfway

1 December 2026, after M4 Balances (`v0.4.0`). The picture shows M3 and M4 (done) and M5 Requests (started). M0–M2 are also done.

![Board halfway](docs/images/board-halfway.png)

### At the end

15 December 2026, after M11 Final Touches (`v1.2.0`). The picture shows M10 Polish and M11 Final Touches (10 issues), all done. M0–M9 are also done, so every column except Done is empty.

![Board at the end](docs/images/board-end.png)

## Sustainability

We use [Lighthouse](https://developer.chrome.com/docs/lighthouse) (in Chrome DevTools) to measure the client's performance. A faster, lighter page uses less energy.

We measured the login page (Lighthouse 12, mobile) on the Docker build at http://localhost:8080/login. "Before" and "After" are from the changes below. "Now" is measured again after the UI update ([#125](../../issues/125)), with the Lighthouse 12 command line (3 runs, the same result each time).

| | Before | After | Now |
|---|---|---|---|
| Performance | 92 | 99 | 99 |
| Accessibility | 100 | 100 | 100 |
| Best practices | 100 | 100 | 100 |
| SEO | 82 | 100 | 100 |
| Page size | 342 KiB | 123 KiB | 130 KiB |
| Largest Contentful Paint | 2.7 s | 1.7 s | 1.8 s |

The page is a bit bigger now, because all pages are in one JavaScript file, and the app has more features (e.g. the request form on the home page).

What we changed:

- **Compression:** nginx sends JavaScript and CSS gzipped (`client/nginx.conf`). This removed most of the page size.
- **Caching:** the built files in `/assets/` have a hash in their name, so the browser keeps them for a year. `index.html` is always checked again, so users still get new versions.
- **Meta description** in `client/index.html`.
- **`robots.txt`** in `client/public/`. Before, nginx answered with `index.html`.

Still possible: split the JavaScript per page, so the login page loads less code (Lighthouse estimates 79 KiB).

## Further work

What we didn't build, but would with more time.

From the case clarifications:

- **Holiday debt:** borrow up to 1 week of weeks 1–5 holiday, as long as the balance is 0 or more on 31 August
- **Balance on a future date:** "how much could I take if I wait until December?"
- **Work schedule as from–to times** (e.g. 08:00–15:30) instead of hours per day
- **Keep holiday days when the schedule changes:** the hours left change, so the number of days left stays the same
- **Change rules from the page:** the admin adds a new value from a start date
- **Exactly one accountant login and one system owner login:** the demo data follows this, but the system doesn't stop an admin from making more

From the old system:

- **Departments:** group the overview by department, like the old system
- **Other absence:** sick days, courses, parental leave and so on. We only handle holiday

Other ideas:

- **Blocks of 5 days:** warn when other holiday isn't taken in blocks of at least 5 days
- **Cancellation by the employer:** accounting cancels approved holiday and writes down why
- **Summer holiday warning:** warn when a year has no 15 working days in a row between 1 May and 30 September
- **Period end and leaving the company:** list the hours that payroll must pay out
- **Login with the company's own system** (single sign-on)
- **Log out other sessions** after a password change
- **Smaller pages:** split the JavaScript per page, so the login page loads less code
- **More help for accounting:** show the hours left afterwards and who else is away, next to each pending request
- **Days next to hours:** show holiday in days and weeks too, the way people think about it
