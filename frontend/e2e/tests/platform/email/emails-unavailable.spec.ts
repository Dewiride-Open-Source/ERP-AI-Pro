import { addUnverifiedSessionCookie } from "../../../fixtures/sign-in";
import { offlineBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import { sessionRenewed } from "../../../pages/identity/auth/session.page";
import { EmailsPage } from "../../../pages/platform/email/emails.page";

test.describe("emails without the API", () => {
  test.skip(
    !offlineBaseURL,
    "E2E_OFFLINE_BASE_URL is not set and Playwright did not start the offline web instance",
  );
  test.use({
    baseURL: offlineBaseURL ?? "",
    persona: null,
    expectedConsoleError: /the server responded with a status of 500/,
  });
  test.beforeEach(async ({ context }) => {
    await addUnverifiedSessionCookie(context, offlineBaseURL ?? "");
  });

  forEachTheme(
    "explains that how emails are sent and the emails are unavailable instead of offering filters or a test email",
    async ({ page, capture }) => {
      const emails = new EmailsPage(page);
      const renewal = sessionRenewed(page);
      await emails.goto();
      expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

      await expect(page).toHaveTitle("Emails · ERP-AI-Pro");
      await expect(emails.deliveryUnavailable).toHaveRole("status");
      await expect(emails.deliveryUnavailable).toContainText("How emails are sent is not available.");
      await expect(emails.deliveryUnavailable).toContainText("The API did not respond.");
      await expect(emails.sendTest).toHaveCount(0);
      await expect(emails.emailsUnavailable).toHaveRole("status");
      await expect(emails.emailsUnavailable).toContainText("The emails are not available.");
      await expect(emails.emailsUnavailable).toContainText("The API did not respond.");
      await expect(emails.list.filters).toHaveCount(0);
      await capture("emails-unavailable");
    },
  );
});
