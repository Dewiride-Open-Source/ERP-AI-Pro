import { randomUUID } from "node:crypto";

import {
  clientApi,
  clientImportChecksApi,
  clientImportsApi,
  clientsApi,
  registeredClient,
} from "../../../fixtures/records/client-records";
import { contactsApi } from "../../../fixtures/records/contact-records";
import {
  engagementApi,
  engagementFilesApi,
  engagementsApi,
  fixedPriceContract,
} from "../../../fixtures/records/engagement-records";
import { gatedBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import {
  clientPath,
  clientsPath,
  editClientPath,
  importClientsPath,
  newClientPath,
} from "../../../pages/clients/core/clients.page";
import { editEngagementPath, newEngagementPath } from "../../../pages/clients/core/engagement-form.page";
import { engagementPath } from "../../../pages/clients/core/engagement.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

// An administrator holds every permission of the module, so only the disabled module can hide its pages from them.
test.describe("clients with the core module disabled", () => {
  test.skip(
    !gatedBaseURL,
    "E2E_GATED_BASE_URL is not set and Playwright did not start the gated web instance",
  );
  test.use({ baseURL: gatedBaseURL ?? "", persona: "administrator" });

  test.describe("its pages", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 404/ });

    forEachTheme("hide the module and answer not found inside the shell", async ({ page, capture }) => {
      const shell = new AppShell(page);

      const response = await page.goto(clientsPath);

      expect(response?.status()).toBe(404);
      await expect(shell.banner).toBeVisible();
      await expect(page.getByRole("heading", { name: "This page does not exist" })).toBeVisible();
      await shell.openNavigation();
      await expect(shell.primaryNavigation).toBeVisible();
      await expect(shell.navigationLink("Clients")).toHaveCount(0);
      await expect(shell.primaryNavigation.getByRole("link")).toHaveText(["Home"]);
      await shell.closeDrawer();
      await capture("clients-disabled");
    });

    test("answer not found for the pages of a client and of a contract with it too", async ({ page }) => {
      const shell = new AppShell(page);
      const id = randomUUID();
      for (const path of [
        newClientPath,
        importClientsPath,
        clientPath(id),
        editClientPath(id),
        newEngagementPath(id),
        engagementPath(id, id),
        editEngagementPath(id, id),
      ]) {
        const response = await page.goto(path);

        expect(response?.status(), path).toBe(404);
        await expect(page.getByRole("heading", { name: "This page does not exist" }), path).toBeVisible();
        await shell.waitUntilInteractive();
      }
    });
  });

  test("the API answers the list, a client, its contact people, its contracts and the additions with the disabled module's problem", async ({
    api,
  }) => {
    const id = randomUUID();
    const answers = [
      { path: clientsApi, response: await api.get(clientsApi) },
      { path: clientApi(id), response: await api.get(clientApi(id)) },
      { path: contactsApi(id), response: await api.get(contactsApi(id)) },
      { path: engagementsApi(id), response: await api.get(engagementsApi(id)) },
      { path: engagementApi(id, id), response: await api.get(engagementApi(id, id)) },
      { path: engagementFilesApi(id), response: await api.get(engagementFilesApi(id)) },
      {
        path: engagementsApi(id),
        response: await api.post(engagementsApi(id), {
          headers: { "Idempotency-Key": randomUUID() },
          data: fixedPriceContract("Refused while the module is disabled", id),
        }),
      },
      {
        path: clientsApi,
        response: await api.post(clientsApi, {
          headers: { "Idempotency-Key": randomUUID() },
          data: registeredClient("Refused while the module is disabled"),
        }),
      },
      {
        path: clientImportChecksApi,
        response: await api.post(clientImportChecksApi, {
          data: { clients: [registeredClient("Refused while the module is disabled")] },
        }),
      },
      {
        path: clientImportsApi,
        response: await api.post(clientImportsApi, {
          headers: { "Idempotency-Key": randomUUID() },
          data: { clients: [registeredClient("Refused while the module is disabled")] },
        }),
      },
    ];

    for (const { path, response } of answers) {
      expect(response.status(), path).toBe(404);
      expect(response.headers()["content-type"], path).toContain("application/problem+json");
      expect(await response.json(), path).toMatchObject({ code: "feature.disabled", instance: path });
    }
  });
});
