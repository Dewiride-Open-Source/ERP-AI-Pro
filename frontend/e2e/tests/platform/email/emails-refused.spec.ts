import type { Page, Request } from "@playwright/test";
import { randomUUID } from "node:crypto";

import {
  deliverEmails,
  emailDeliveryApi,
  emailMessagesApi,
  emailPrefix,
  queueEmail,
  readEmails,
  readEmailTo,
  sendEmailAgainApi,
  testEmailApi,
  type EmailSeed,
} from "../../../fixtures/records/emails";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { endEntraSession, signIn } from "../../../fixtures/sign-in";
import { expect, forEachTheme, test, themes } from "../../../fixtures/test";
import { isSignInPage, LoginPage, sessionEndedNotice } from "../../../pages/identity/auth/login.page";
import { sessionRenewed } from "../../../pages/identity/auth/session.page";
import { EmailsPage, emailsPath } from "../../../pages/platform/email/emails.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const notResendable =
  "This email has been sent or is being sent by now. Reload the page to see where it stands.";

const unreachable = "The ERP service did not respond. Try again.";

const noPermission = "You do not have permission to do this.";

function isServerFunctionCall(request: Request): boolean {
  return (
    request.method() === "POST" &&
    new URL(request.url()).pathname === emailsPath &&
    request.headers()["next-action"] !== undefined
  );
}

function serverFunctionCall(page: Page): Promise<Request> {
  return page.waitForRequest(isServerFunctionCall);
}

function callHeaders(call: Request): Record<string, string> {
  const headers = call.headers();
  return Object.fromEntries(
    ["next-action", "next-router-state-tree", "accept", "content-type", "origin"].flatMap((name) =>
      headers[name] === undefined ? [] : [[name, headers[name]]],
    ),
  );
}

test.describe("emails that cannot be sent as asked", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("explains a try that a change elsewhere made out of date beside its button, again when it is retried", async ({
        page,
        api,
        request,
        capture,
      }) => {
        const emails = new EmailsPage(page);
        const seed: EmailSeed = {
          recipientName: "Kiran Desai",
          recipientAddress: `${emailPrefix("stale")}@example.com`,
          subject: "Approval waiting: Laptop for the Jaipur office",
        };
        const id = await queueEmail(request, seed);
        await deliverEmails(request, seed.recipientAddress, "senderRefused");

        await emails.goto(`?search=${seed.recipientAddress}`);
        await emails.waitUntilInteractive();
        const sentElsewhere = await api.post(sendEmailAgainApi(id));
        expect(sentElsewhere.status(), "the try asked for elsewhere").toBe(200);
        expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);

        const email = await emails.email(seed.subject);
        const tryNow = emails.sendAgain(email);
        const refusal = emails.sendAgainError(email);
        await tryNow.click();
        await expect(refusal).toHaveRole("alert");
        await expect(refusal).toContainText(notResendable);
        await expect(refusal).toContainText("Reference: ");
        await expect(refusal).toBeInViewport();
        expect((await refusal.boundingBox())?.width, "room for a few words on each line").toBeGreaterThan(
          180,
        );
        expect(await emails.overflow(), "the list with a refusal").toBeLessThanOrEqual(0);
        await expect(tryNow).toBeFocused();
        await expect(emails.state(email)).toContainText("Tries again at");
        await capture("email-try-refused", emails.emailsCard);

        const release = await holdServerFunctionCalls(page, emailsPath);
        await tryNow.click();
        await expect(refusal).toHaveCount(0);
        await expect(tryNow).toHaveAttribute("aria-busy", "true");
        release();
        await expect(refusal).toHaveRole("alert");
        await expect(refusal).toContainText(notResendable);
        await expect(tryNow).not.toHaveAttribute("aria-busy");
      });

      test("keeps a refusal and long values inside their card on a screen 360 or 320 pixels wide", async ({
        page,
        api,
        request,
        capture,
      }) => {
        const emails = new EmailsPage(page);
        const prefix = emailPrefix("narrow");
        const seed: EmailSeed = {
          recipientName: "Venkatanarasimharajuvaripeta Subrahmanyeswara Lakshminarayanan",
          recipientAddress: `${prefix}-${"accounts-payable-".repeat(2)}jaipur@example.com`,
          subject: `Approval waiting: ${"PurchaseOrderForTheJaipurOffice".repeat(3)}`,
        };
        const id = await queueEmail(request, seed);
        await deliverEmails(request, seed.recipientAddress, "senderRefused");
        await page.setViewportSize({ width: 360, height: 800 });

        await emails.goto(`?search=${prefix}`);
        await emails.waitUntilInteractive();
        expect(await emails.list.showsCards(), "the emails shown as cards").toBe(true);
        const sentElsewhere = await api.post(sendEmailAgainApi(id));
        expect(sentElsewhere.status(), "the try asked for elsewhere").toBe(200);
        const email = await emails.email(seed.subject);
        await emails.sendAgain(email).click();
        await expect(emails.sendAgainError(email)).toContainText(notResendable);

        for (const width of [360, 320]) {
          await page.setViewportSize({ width, height: 800 });
          await expect
            .poll(() => emails.overflow(), { message: `the cards at ${width} pixels` })
            .toBeLessThanOrEqual(0);
          await capture(`email-try-refused-${width}`, emails.emailsCard);
        }
      });

      test.describe("when the call does not reach the web server", () => {
        // Chromium logs the provoked reset; WebKit and Firefox log nothing for it.
        test.use({ expectedConsoleError: /^Failed to load resource: net::ERR_CONNECTION_RESET$/ });

        test("says so beside the button and sends the test email once the service answers again", async ({
          page,
          context,
          request,
          api,
          capture,
        }) => {
          const emails = new EmailsPage(page);
          const workEmail = `${emailPrefix("unreachable")}@example.com`;
          await signIn(context.request, "administrator", workEmail);
          await emails.goto(`?search=${workEmail}`);
          await emails.waitUntilInteractive();
          const calls = `**${emailsPath}*`;

          await page.route(calls, (route) =>
            isServerFunctionCall(route.request()) ? route.abort("connectionreset") : route.fallback(),
          );
          await emails.sendTest.click();
          await expect(emails.sendTestError).toHaveRole("alert");
          await expect(emails.sendTestError).toHaveText(unreachable);
          await expect(emails.sendTest).toBeFocused();
          await capture("email-test-unreachable", emails.deliveryCard);
          expect(await readEmails(api, workEmail), "the emails of the call that never arrived").toEqual([]);

          await page.unroute(calls);
          await emails.sendTest.click();
          await expect(new AppShell(page).toast(`A test email to ${workEmail} is on its way.`)).toBeVisible();
          await expect(emails.sendTestError).toHaveCount(0);
          expect(await deliverEmails(request, workEmail)).toHaveLength(1);
        });
      });
    });
  }

  test("sends a person whose session ended to the sign-in page and leaves the email as it is", async ({
    page,
    baseURL,
    context,
    entraSession,
    api,
    request,
  }) => {
    const emails = new EmailsPage(page);
    const seed: EmailSeed = {
      recipientName: "Farah Khan",
      recipientAddress: `${emailPrefix("ended")}@example.com`,
      subject: "Approval waiting: Travel to Pune",
    };
    await queueEmail(request, seed);
    await deliverEmails(request, seed.recipientAddress, "rejected");
    const query = `?search=${encodeURIComponent(seed.recipientAddress)}`;

    const renewed = sessionRenewed(page);
    await emails.goto(query);
    await emails.waitUntilInteractive();
    await renewed;
    await endEntraSession(request, entraSession);
    await emails.sendAgain(await emails.email(seed.subject)).click();

    await expect(page).toHaveURL(
      isSignInPage(new URL(baseURL ?? "").origin, `${emailsPath}${query}`, "session-ended"),
    );
    await expect(new LoginPage(page).notice).toHaveText(sessionEndedNotice);
    // A page that is still open renews its own session, so it goes before another person signs in through the same browser.
    await page.goto("about:blank");
    await signIn(context.request, "administrator");
    expect((await readEmailTo(api, seed.recipientAddress)).state).toBe("failed");
  });

  test("refuses its Server Functions to a person without the permission and sends nothing", async ({
    page,
    context,
    playwright,
    baseURL,
    api,
    request,
  }) => {
    const emails = new EmailsPage(page);
    const shell = new AppShell(page);
    const prefix = emailPrefix("replayed");
    const administrator = `${prefix}-administrator@example.com`;
    const employee = `${prefix}-employee@example.com`;
    const sent: EmailSeed = {
      recipientName: "Ravi Kumar",
      recipientAddress: `${prefix}-sent@example.com`,
      subject: "Approval waiting: Office chairs",
    };
    const kept: EmailSeed = {
      recipientName: "Divya Menon",
      recipientAddress: `${prefix}-kept@example.com`,
      subject: "Approval waiting: Broadband renewal",
    };
    const sentId = await queueEmail(request, sent);
    const keptId = await queueEmail(request, kept);
    for (const { recipientAddress } of [sent, kept]) {
      await deliverEmails(request, recipientAddress, "rejected");
    }
    await signIn(context.request, "administrator", administrator);

    // An employee's page offers neither button, so the calls are the ones an administrator's page sends, captured and sent again
    // with the employee's session, which lives in a request context of its own, the row's for the other email.
    await emails.goto(`?search=${prefix}`);
    await emails.waitUntilInteractive();
    const sendAgain = serverFunctionCall(page);
    await emails.sendAgain(await emails.email(sent.subject)).click();
    const sendAgainCall = await sendAgain;
    await expect(shell.toast("The email is being sent again.")).toBeVisible();
    const sendTest = serverFunctionCall(page);
    await emails.sendTest.click();
    const sendTestCall = await sendTest;
    await expect(shell.toast(`A test email to ${administrator} is on its way.`)).toBeVisible();
    const sendKept = (sendAgainCall.postData() ?? "").replace(sentId, keptId);
    expect(sendKept, "the call names the other email").toContain(keptId);

    const colleague = await playwright.request.newContext({
      ...(baseURL === undefined ? {} : { baseURL }),
      ignoreHTTPSErrors: true,
    });
    try {
      await signIn(colleague, "accountant", employee);
      for (const { call, body } of [
        { call: sendAgainCall, body: sendKept },
        { call: sendTestCall, body: sendTestCall.postData() ?? "" },
      ]) {
        const replayed = await colleague.post(call.url(), { headers: callHeaders(call), data: body });
        expect(replayed.status()).toBe(200);
        expect(await replayed.text()).toContain(noPermission);
      }
    } finally {
      await colleague.dispose();
    }

    expect((await readEmailTo(api, kept.recipientAddress)).state, "the other email").toBe("failed");
    expect(await readEmails(api, employee), "the emails to the employee").toEqual([]);
  });
});

test.describe("emails for an employee", () => {
  forEachTheme("tells them they have no access to the emails", async ({ page, capture }) => {
    const shell = new AppShell(page);

    await page.goto(emailsPath);

    await expect(
      page.getByRole("heading", { name: "You do not have access to this page", level: 1 }),
    ).toBeVisible();
    await expect(page).toHaveTitle(/No access · ERP-AI-Pro/);
    await expect(page.getByTestId("email-delivery-card")).toHaveCount(0);
    await expect(page.getByTestId("emails-card")).toHaveCount(0);
    await expect(page.getByRole("main")).toMatchAriaSnapshot(`
      - main:
        - heading "You do not have access to this page" [level=1]
        - paragraph: Ask an administrator for access.
        - link "Go to the home page"
    `);
    await capture("emails-no-access");
    await shell.openNavigation();
    await expect(shell.primaryNavigation).toBeVisible();
    await expect(shell.navigationLink("Emails")).toHaveCount(0);
    await shell.closeDrawer();
  });

  test("the API refuses them how emails are sent, the emails, a test email and another try", async ({
    api,
    request,
  }) => {
    const id = await queueEmail(request, {
      recipientName: "Kiran Desai",
      recipientAddress: `${emailPrefix("employee")}@example.com`,
      subject: "Approval waiting: Laptop for the Jaipur office",
    });

    const answers = [
      { path: emailDeliveryApi, response: await api.get(emailDeliveryApi) },
      { path: emailMessagesApi, response: await api.get(emailMessagesApi) },
      {
        path: testEmailApi,
        response: await api.post(testEmailApi, { headers: { "Idempotency-Key": randomUUID() } }),
      },
      { path: sendEmailAgainApi(id), response: await api.post(sendEmailAgainApi(id)) },
    ];

    for (const { path, response } of answers) {
      expect(response.status(), path).toBe(403);
      expect(await response.json(), path).toMatchObject({ code: "request.forbidden" });
    }
  });
});
