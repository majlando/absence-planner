// The E2E tests run against http://localhost:8080 (Docker Compose: the API and client together).
import { defineConfig } from '@playwright/test'

// Reads ADMIN_EMAIL and ADMIN_PASSWORD from the project's .env file.
process.loadEnvFile('../.env')

export default defineConfig({
  use: { baseURL: 'http://localhost:8080' },
})
