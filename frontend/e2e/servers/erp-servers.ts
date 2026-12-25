import { fileURLToPath } from "node:url";

import type { PlaywrightTestConfig } from "@playwright/test";

import {
  apiBaseURL,
  baseURL,
  gatedApiBaseURL,
  gatedBaseURL,
  offlineBaseURL,
  startServers,
  unreachableApiURL,
  webPorts,
} from "../fixtures/targets";

type ErpServer = Extract<PlaywrightTestConfig["webServer"], readonly unknown[]>[number];

export type ErpUnderTest = {
  readonly apiHost: string;
  readonly webApp: string;
  readonly moduleFlags: readonly string[];
};

const isCI = Boolean(process.env.CI);
const testingEnvironment = { ASPNETCORE_ENVIRONMENT: "Testing" };
const httpsFront = fileURLToPath(new URL("./https-front.ts", import.meta.url));

const portOf = (origin: string | undefined) => new URL(origin ?? "").port;
const webOrigin = (port: number) => `http://127.0.0.1:${port}`;

// The web app runs three times: with its API, without one, and with an API whose modules are all disabled. Playwright starts them
// from its runner alone, because every worker reads the configuration too.
export function erpServers({ apiHost, webApp, moduleFlags }: ErpUnderTest): ErpServer[] {
  if (!startServers || process.env.TEST_WORKER_INDEX !== undefined) return [];
  const startApi = `dotnet run --project ../../backend/${apiHost} --no-build --`;
  const nextStart = (port: number) => `pnpm --filter ${webApp} exec next start -H 127.0.0.1 -p ${port}`;

  return [
    {
      name: "api",
      command: `${startApi} --port ${portOf(apiBaseURL)} --web-origin ${baseURL}`,
      url: `${apiBaseURL}/healthz/live`,
      reuseExistingServer: !isCI,
      timeout: 180_000,
      gracefulShutdown: { signal: "SIGTERM", timeout: 10_000 },
      env: testingEnvironment,
    },
    {
      name: "web",
      command: nextStart(webPorts.primary),
      url: `${webOrigin(webPorts.primary)}/healthz`,
      reuseExistingServer: !isCI,
      timeout: 120_000,
      env: { API_INTERNAL_URL: apiBaseURL },
    },
    {
      name: "web without an api",
      command: nextStart(webPorts.offline),
      url: `${webOrigin(webPorts.offline)}/healthz`,
      reuseExistingServer: !isCI,
      timeout: 120_000,
      env: { API_INTERNAL_URL: unreachableApiURL },
    },
    {
      name: "gated api",
      command: `${startApi} --port ${portOf(gatedApiBaseURL)} --web-origin ${gatedBaseURL ?? ""}`,
      url: `${gatedApiBaseURL}/healthz/live`,
      reuseExistingServer: !isCI,
      timeout: 180_000,
      gracefulShutdown: { signal: "SIGTERM", timeout: 10_000 },
      env: {
        ...testingEnvironment,
        ...Object.fromEntries(
          moduleFlags.flatMap((flag, index) => [
            [`feature_management__feature_flags__${index}__id`, flag],
            [`feature_management__feature_flags__${index}__enabled`, "false"],
          ]),
        ),
      },
    },
    {
      name: "gated web",
      command: nextStart(webPorts.gated),
      url: `${webOrigin(webPorts.gated)}/healthz`,
      reuseExistingServer: !isCI,
      timeout: 120_000,
      env: { API_INTERNAL_URL: gatedApiBaseURL },
    },
    {
      name: "https",
      command: [
        `node "${httpsFront}"`,
        `${portOf(baseURL)}=${webOrigin(webPorts.primary)}`,
        `${portOf(offlineBaseURL)}=${webOrigin(webPorts.offline)}`,
        `${portOf(gatedBaseURL)}=${webOrigin(webPorts.gated)}`,
      ].join(" "),
      url: `${baseURL}/healthz`,
      ignoreHTTPSErrors: true,
      reuseExistingServer: !isCI,
      timeout: 60_000,
    },
  ];
}
