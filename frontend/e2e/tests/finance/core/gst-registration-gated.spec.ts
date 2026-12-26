import { randomUUID } from "node:crypto";

import {
  financialYear,
  gstRegistrationApi,
  letterApi,
  lettersApi,
} from "../../../fixtures/records/company-gst";
import { gatedBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import { gstRegistrationPath } from "../../../pages/finance/core/gst-registration.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

// An administrator holds every permission of the module, so only the disabled module can hide its page from them.
test.describe("the GST registration with its module disabled", () => {
  test.skip(
    !gatedBaseURL,
    "E2E_GATED_BASE_URL is not set and Playwright did not start the gated web instance",
  );
  test.use({ baseURL: gatedBaseURL ?? "", persona: "administrator" });

  test.describe("its page", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 404/ });

    forEachTheme("hides the module and answers not found inside the shell", async ({ page, capture }) => {
      const shell = new AppShell(page);

      const response = await page.goto(gstRegistrationPath);

      expect(response?.status()).toBe(404);
      await expect(shell.banner).toBeVisible();
      await expect(page.getByRole("heading", { name: "This page does not exist" })).toBeVisible();
      await shell.openNavigation();
      await expect(shell.primaryNavigation).toBeVisible();
      await expect(shell.navigationLink("GST registration")).toHaveCount(0);
      await shell.closeDrawer();
      await capture("gst-registration-disabled");
    });
  });

  test("the API answers every route with the disabled module's problem", async ({ api }) => {
    const letter = letterApi(financialYear());
    const gstin = "27AAAAA0000A1Z5";
    const number = "AD270326000000A";
    const answers = [
      { path: gstRegistrationApi, response: await api.get(gstRegistrationApi) },
      {
        path: gstRegistrationApi,
        response: await api.post(gstRegistrationApi, {
          headers: { "Idempotency-Key": randomUUID() },
          data: { gstin },
        }),
      },
      {
        path: gstRegistrationApi,
        response: await api.put(gstRegistrationApi, { data: { gstin, version: "AAAAAAAAB9E=" } }),
      },
      {
        path: lettersApi,
        response: await api.post(lettersApi, {
          headers: { "Idempotency-Key": randomUUID() },
          data: { financialYear: financialYear(), number },
        }),
      },
      { path: letter, response: await api.put(letter, { data: { number, version: "AAAAAAAAB9E=" } }) },
      { path: letter, response: await api.delete(letter) },
    ];

    for (const { path, response } of answers) {
      expect(response.status(), path).toBe(404);
      expect(response.headers()["content-type"], path).toContain("application/problem+json");
      expect(await response.json(), path).toMatchObject({ code: "feature.disabled", instance: path });
    }
  });
});
