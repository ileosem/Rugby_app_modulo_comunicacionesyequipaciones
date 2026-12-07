import process from 'node:process';
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: 'list',
  use: {
    baseURL: 'http://127.0.0.1:5173',
    trace: 'on-first-retry'
  },
  projects: [
    {
      name: 'mobile-pwa',
      use: {
        ...devices['Desktop Chrome'],
        viewport: { width: 390, height: 820 },
        isMobile: true,
        hasTouch: true
      }
    },
    {
      name: 'desktop-web',
      use: {
        ...devices['Desktop Chrome'],
        viewport: { width: 1440, height: 900 },
        isMobile: false,
        hasTouch: false
      }
    }
  ],
  webServer: {
    command: 'npm run dev -- --host 127.0.0.1 --port 5173 --strictPort',
    url: 'http://127.0.0.1:5173',
    reuseExistingServer: !process.env.CI
  }
});