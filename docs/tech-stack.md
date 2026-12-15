# Tech stack requirements

What the solution must have, and how we do it.

## Tests

Key areas of the solution must be tested.

| Requirement | How we do it |
|---|---|
| Unit tests | xUnit in `api/UnitTests`, Vitest in `client/` |
| Integration tests | xUnit + a real PostgreSQL in Docker (Testcontainers) in `api/IntegrationTests` |
| E2E tests | Playwright in `e2e/` |

## GitHub

| Requirement | How we do it |
|---|---|
| GitHub Projects (Kanban or Scrum) | A Kanban board: Backlog → Ready → In progress → In review → Done |
| GitHub Issues tied to the repository | One issue per task, with a user story and acceptance criteria (see the README) |
| Branching | One branch per issue: `<issue-number>-<few-words>` |
| Pull requests | Every change goes into `main` through a PR with `Closes #N` |
| Code reviews | We work alone, so we review our own PR: read the **Files changed** tab before merging |
| GitHub Actions | Run all tests on every push to `main` and every PR to `main` (`.github/workflows/ci.yml`) |

## The application

A distributed application made of **2 independent applications**: a client and an API.

### React client

| Requirement | How we do it |
|---|---|
| React | `client/` |
| React Router | Pages with loaders and actions |
| TypeScript, no plain JavaScript in the source code | All source files are `.ts` / `.tsx` |
| swagger-typescript-api to talk to the backend | `npm run gen:api` makes `client/src/api/ApiClient.ts` |

### .NET Web API

| Requirement | How we do it |
|---|---|
| .NET Web API | `api/` |
| A relational database through linq2db | PostgreSQL with linq2db |
| Server-side validation | Bad input returns `400` with the errors |
| OpenAPI / Swagger as living documentation | NSwag, at `/swagger` |
| GUIDs, not numeric IDs | Every ID is a GUID |
| A central relational database in the cloud | PostgreSQL in Docker on the Hetzner server |

## Deployment

| Requirement | How we do it |
|---|---|
| The whole system is deployed to the cloud | Docker Compose on a Hetzner server (EU), with Caddy for HTTPS. Links in the README |

## Security

| Requirement | How we do it |
|---|---|
| The system has users | `users` table, managed by the admin |
| Users can log in | Email and password. The API gives a JWT, valid for 8 hours, sent as `Authorization: Bearer ...`. After 5 wrong passwords in a row, the login is locked for 15 minutes |
| Passwords are handled safely | Hashed with Argon2id and a random salt (`Konscious.Security.Cryptography.Argon2`) |
| Authorization policies decide who can access what | A role on each endpoint, listed in the README |
| No secrets for the deployed system in git | Secrets (including `JWT_SECRET`) live in `.env`, which is git-ignored. `.env.example` has placeholders |

## README

The `README.md` in the root of the repo must have:

- [x] Security policies: who can access what
- [x] Current state: what works, known bugs
- [x] Links to the deployed system: the client and the API (preferably straight to Swagger)
- [x] Testing strategy (TDD or TL)
- [x] The GitHub Project board, halfway and at the end
- [x] Sustainability: Lighthouse before and after
- [x] Further work: what we didn't do, but would have done with more time
