import { addUnverifiedSessionCookie } from "../../../fixtures/sign-in";
import { offlineBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import { GstRegistrationPage } from "../../../pages/finance/core/gst-registration.page";
import { sessionRenewed } from "../../../pages/identity/auth/session.page";

test.describe("the GST registration without the API", () => {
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

  forEachTheme("explains that the registration is not available", async ({ page, capture }) => {
    const registration = new GstRegistrationPage(page);
    const renewal = sessionRenewed(page);
    await registration.goto();
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("GST registration · ERP-AI-Pro");
    await expect(registration.unavailable).toHaveRole("status");
    await expect(registration.unavailable).toHaveText(
      "The GST registration is not available.The API did not respond.",
    );
    await expect(registration.card).toHaveCount(0);
    await expect(page.getByRole("main").getByRole("button")).toHaveCount(0);
    await capture("gst-registration-unavailable");
  });
});
