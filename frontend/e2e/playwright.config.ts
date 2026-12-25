import { fileURLToPath } from "node:url";

import { defineConfig, devices } from "@playwright/test";

import { baseURL, gatedFeatureFlags, productionURL } from "./fixtures/targets";
import { erpServers } from "./servers/erp-servers";

const isCI = Boolean(process.env.CI);
const productionTests = "**/tests/production/**";
const browserOnly = { testIgnore: ["**/tests/smoke/**", productionTests] };

export default defineConfig({
  testDir: "./tests",
  outputDir: "./test-results",
  globalSetup: fileURLToPath(new URL("./global-setup.ts", import.meta.url)),
  fullyParallel: true,
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  ...(isCI && { workers: 2 }),
  reporter: isCI ? [["list"], ["blob"], ["github"]] : [["list"], ["html", { open: "never" }]],
  timeout: 30_000,
  expect: { timeout: 10_000 },
  use: {
    baseURL,
    ignoreHTTPSErrors: true,
    trace: "on-first-retry",
    video: "retain-on-failure",
    screenshot: "on",
    locale: "en-IN",
    timezoneId: "Asia/Kolkata",
  },
  projects: productionURL
    ? [
        {
          name: "production",
          testMatch: productionTests,
          use: { ...devices["Desktop Chrome"], baseURL: productionURL, ignoreHTTPSErrors: false },
        },
      ]
    : [
        { name: "chromium", use: { ...devices["Desktop Chrome"] }, testIgnore: productionTests },
        { name: "firefox", use: { ...devices["Desktop Firefox"] }, ...browserOnly },
        { name: "webkit", use: { ...devices["Desktop Safari"] }, ...browserOnly },
        { name: "mobile-android", use: { ...devices["Pixel 10"] }, ...browserOnly },
        { name: "mobile-ios", use: { ...devices["iPhone 17"] }, ...browserOnly },
        { name: "tablet-ios", use: { ...devices["iPad (gen 11)"] }, ...browserOnly },
      ],
  webServer: erpServers({
    apiHost: "Tests/EndToEnd/Dewiride.Erp.Testing.EndToEndHost",
    webApp: "@dewiride/erp-web",
    moduleFlags: gatedFeatureFlags,
  }),
});
