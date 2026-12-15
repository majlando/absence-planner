// Vite: the dev server and the build. Vitest (the client tests) reads it too.
/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    // In development, /api calls are forwarded to the .NET API.
    proxy: { '/api': 'http://localhost:5000' },
  },
  test: {
    // The tests run in a fake browser.
    environment: 'jsdom',
  },
})
