import { randomUUID } from "node:crypto";

import {
  emailDeliveryApi,
  emailMessagesApi,
  sendEmailAgainApi,
  testEmailApi,
} from "../../../fixtures/records/emails";
import { gatedBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import { emailsPath } from "../../../pages/platform/email/emails.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

// An administrator holds every permission of the emails, so only the disabled module can hide its page from them.
test.describe("emails with the email module disabled", () => {
  test.skip(
    !gatedBaseURL,
    "E2E_GATED_BASE_URL is not set and Playwright did not start the gated web instance",
  );
  test.use({ baseURL: gatedBaseURL ?? "", persona: "administrator" });

  test.describe("its page", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 404/ });

    forEachTheme("hides the module and answers not found inside the shell", async ({ page, capture }) => {
      const shell = new AppShell(page);

      const response = await page.goto(emailsPath);

      expect(response?.status()).toBe(404);
      await expect(shell.banner).toBeVisible();
      await expect(page.getByRole("heading", { name: "This page does not exist" })).toBeVisible();
      await shell.openNavigation();
      await expect(shell.primaryNavigation).toBeVisible();
      await expect(shell.navigationLink("Emails")).toHaveCount(0);
      await expect(shell.primaryNavigation.getByRole("link")).toHaveText(["Home"]);
      await shell.closeDrawer();
      await capture("emails-disabled");
    });
  });

  test("the API answers how emails are sent, the emails, a test email and another try with the disabled module's problem", async ({
    api,
  }) => {
    const sendAgain = sendEmailAgainApi(randomUUID());
    const answers = [
      { path: emailDeliveryApi, response: await api.get(emailDeliveryApi) },
      { path: emailMessagesApi, response: await api.get(emailMessagesApi) },
      {
        path: testEmailApi,
        response: await api.post(testEmailApi, { headers: { "Idempotency-Key": randomUUID() } }),
      },
      { path: sendAgain, response: await api.post(sendAgain) },
    ];

    for (const { path, response } of answers) {
      expect(response.status(), path).toBe(404);
      expect(response.headers()["content-type"], path).toContain("application/problem+json");
      expect(await response.json(), path).toMatchObject({ code: "feature.disabled", instance: path });
    }
  });
});
