import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: './tests/e2e', fullyParallel: false, workers: 1, timeout: 40_000,
  reporter: 'list',
  use: {
    baseURL: process.env.E2E_BASE_URL || 'https://127.0.0.1:5173',
    browserName: 'chromium',
    launchOptions: {
      executablePath: process.env.E2E_CHROME,
      // Trust only the temporary test certificate's public key, not arbitrary certificates.
      args: process.env.E2E_CERT_SPKI ? [`--ignore-certificate-errors-spki-list=${process.env.E2E_CERT_SPKI}`] : [],
    },
    trace: 'retain-on-failure', screenshot: 'only-on-failure',
  },
})
