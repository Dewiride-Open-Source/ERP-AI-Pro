import { defineConfig, devices } from "@playwright/test";

import { gatedFeatureFlags } from "./fixtures/targets";
import community from "./playwright.config";
import { erpServers } from "./servers/erp-servers";

export default defineConfig({
  ...community,
  testDir: "./extension",
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: erpServers({
    apiHost: "Tests/Extension/Tests/EndToEnd/Dewiride.Erp.Extension.Testing.EndToEndHost",
    webApp: "@dewiride/erp-web-extension",
    moduleFlags: [...gatedFeatureFlags, "Erp.Modules.Samples.Notebook"],
  }),
});
