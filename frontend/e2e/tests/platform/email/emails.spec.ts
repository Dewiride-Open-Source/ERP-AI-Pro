import type { APIRequestContext, Page } from "@playwright/test";

import {
  deliverEmails,
  emailPrefix,
  queueEmail,
  readEmails,
  readEmailTo,
  sendEmailAgainApi,
  testEmailSubject,
  type EmailRecord,
  type EmailSeed,
  type MailServiceAnswer,
} from "../../../fixtures/records/emails";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { signIn } from "../../../fixtures/sign-in";
import { offlineBaseURL } from "../../../fixtures/targets";
import { expect, test, themes, type SignedInApi } from "../../../fixtures/test";
import { sessionRenewed } from "../../../pages/identity/auth/session.page";
import {
  EmailsPage,
  emailsPath,
  istDateTime,
  testEmailToast,
} from "../../../pages/platform/email/emails.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

type ListSeed = {
  readonly recipientName: string;
  readonly subject: string;
  readonly answer?: MailServiceAnswer;
};

type ShownEmail = {
  readonly state: string;
  readonly problem?: string;
  readonly action?: "Try now" | "Send again";
};

const pageSize = 10;

const createdSort = "Sorted by Created, latest first.";

const senderRefused = "Microsoft 365 does not let the ERP send from its email address.";

const rejected = "Microsoft 365 did not accept this email. One of its addresses may be wrong.";

const quoted = JSON.stringify;

// The page reads itself again 2, 5 and 12 seconds after an action, so what happened to an email meanwhile shows by then.
const byItself = { timeout: 20_000 };

const indiaDate = new Intl.DateTimeFormat("en-CA", {
  timeZone: "Asia/Kolkata",
  year: "numeric",
  month: "2-digit",
  day: "2-digit",
});

const longIndiaDate = new Intl.DateTimeFormat("en-IN", {
  timeZone: "Asia/Kolkata",
  day: "numeric",
  month: "long",
  year: "numeric",
});

const indiaMonth = new Intl.DateTimeFormat("en-IN", { timeZone: "Asia/Kolkata", month: "long" });

// Eleven emails, one more than the first page holds, in every state: four sent, three that could not be sent, two that wait for
// their next try and two that leave in a moment. The newest one's subject holds the characters that mean something to an address,
// to a filter and to a database search, so a search for it finds it only when each of them travels as text.
function listSeeds(prefix: string): readonly ListSeed[] {
  return [
    {
      recipientName: "Kiran Desai",
      subject: "Approval waiting: Laptop for the Jaipur office",
      answer: "taken",
    },
    { recipientName: "Farah Khan", subject: "Approval waiting: Travel to Pune", answer: "rejected" },
    { recipientName: "Ravi Kumar", subject: "Approval waiting: Office chairs", answer: "senderRefused" },
    { recipientName: "Neha Joshi", subject: "Approval waiting: Annual maintenance contract" },
    { recipientName: `Meera ${prefix}`, subject: "3 approvals are waiting for you", answer: "taken" },
    { recipientName: "Arjun Mehta", subject: "Approval waiting: Printer toner", answer: "rejected" },
    { recipientName: "Sana Shaikh", subject: "2 approvals are waiting for you", answer: "taken" },
    { recipientName: "Imran Qureshi", subject: "Approval waiting: Trade fair stall", answer: "rejected" },
    { recipientName: "Divya Menon", subject: "Approval waiting: Broadband renewal", answer: "senderRefused" },
    { recipientName: "Rohan Bhatt", subject: "Approval waiting: Fire extinguishers" },
    {
      recipientName: "Leela Thomas",
      subject: `Due today: 50% advance; PO #17 & ${prefix}?`,
      answer: "taken",
    },
  ];
}

async function seedEmails(request: APIRequestContext, prefix: string): Promise<void> {
  for (const [index, { answer, ...seed }] of listSeeds(prefix).entries()) {
    const recipientAddress = `${prefix}-${String(index + 1).padStart(2, "0")}@example.com`;
    const id = await queueEmail(request, { ...seed, recipientAddress });
    if (answer !== undefined) {
      expect(await deliverEmails(request, recipientAddress, answer), "the email handed over").toEqual([id]);
    }
  }
}

async function seedRejected(
  request: APIRequestContext,
  purpose: string,
): Promise<{ readonly id: string; readonly seed: EmailSeed }> {
  const seed: EmailSeed = {
    recipientName: "Farah Khan",
    recipientAddress: `${emailPrefix(purpose)}@example.com`,
    subject: "Approval waiting: Travel to Pune",
  };
  const id = await queueEmail(request, seed);
  expect(await deliverEmails(request, seed.recipientAddress, "rejected")).toEqual([id]);
  return { id, seed };
}

// The web instance without an API answers a reading of the page as this one does while its own API is away.
async function answerReadingsWithoutTheApi(page: Page): Promise<() => Promise<void>> {
  const isEmailsPage = (url: URL) => url.pathname === emailsPath;
  await page.route(isEmailsPage, async (route) => {
    const { pathname, search } = new URL(route.request().url());
    await route.fulfill({ response: await route.fetch({ url: `${offlineBaseURL}${pathname}${search}` }) });
  });
  return () => page.unroute(isEmailsPage);
}

async function firstSubjects(api: SignedInApi, prefix: string, sort: string): Promise<string[]> {
  return (await readEmails(api, prefix, sort)).slice(0, pageSize).map((email) => email.subject);
}

// An accessible name holding ": " reads as a YAML mapping inside a snapshot, so such a node is written as a quoted YAML string.
function quotedNode(node: string): string {
  return `'${node.replaceAll("'", "''")}'`;
}

function emailSnapshot(email: EmailRecord, { state, problem, action }: ShownEmail, cards: boolean): string {
  const { name, address } = email.recipients[0] ?? { name: "", address: "" };
  const values: readonly {
    readonly label: string;
    readonly text?: string;
    readonly lines?: readonly string[];
  }[] = [
    { label: "To", lines: ["- list:", `  - listitem: ${quoted(`${name} ${address}`)}`] },
    problem === undefined
      ? { label: "State", text: state }
      : { label: "State", lines: [`- text: ${quoted(state)}`, `- paragraph: ${quoted(problem)}`] },
    { label: "Created", text: istDateTime(email.queuedAt) },
    { label: "Sent", text: email.sentAt === null ? "Not sent" : istDateTime(email.sentAt) },
  ];
  const button =
    action === undefined
      ? undefined
      : `- ${quotedNode(`button ${quoted(`${action}: ${email.subject}, to ${name}`)}`)}`;
  if (cards) {
    return [
      "- listitem:",
      `  - text: ${quoted(email.subject)}`,
      ...values.flatMap(({ label, text, lines = [] }) => [
        `  - term: ${label}`,
        text === undefined ? "  - definition:" : `  - definition: ${quoted(text)}`,
        ...lines.map((line) => `    ${line}`),
      ]),
      ...(button === undefined ? [] : [`  ${button}`]),
    ].join("\n");
  }
  return [
    "- row:",
    `  - ${quotedNode(`rowheader ${quoted(email.subject)}`)}`,
    ...values.flatMap(({ text, lines = [] }) => [
      text === undefined ? "  - cell:" : `  - ${quotedNode(`cell ${quoted(text)}`)}`,
      ...lines.map((line) => `    ${line}`),
    ]),
    ...(button === undefined ? ["  - cell"] : ["  - cell:", `    ${button}`]),
  ].join("\n");
}

function isoIndiaDate(instant: string): string {
  return indiaDate.format(new Date(instant));
}

function dayBefore(isoDate: string): string {
  const day = new Date(`${isoDate}T00:00:00Z`);
  day.setUTCDate(day.getUTCDate() - 1);
  return day.toISOString().slice(0, 10);
}

function typedDate(isoDate: string): string {
  const [year, month, day] = isoDate.split("-");
  return `${day}-${month}-${year}`;
}

test.describe("emails", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("says how emails are sent and sends the person a test email, which shows as sent by itself", async ({
        page,
        context,
        request,
        api,
        capture,
      }) => {
        test.slow();
        const emails = new EmailsPage(page);
        const shell = new AppShell(page);
        const prefix = emailPrefix("test");
        const workEmail = `${prefix}@example.com`;
        const { person } = await signIn(context.request, "administrator", workEmail);

        await emails.goto(`?search=${prefix}`);
        await emails.waitUntilInteractive();
        await expect(page).toHaveTitle("Emails · ERP-AI-Pro");
        await expect(emails.deliveryUnavailable).toHaveCount(0);
        await expect(emails.deliveryCard).toMatchAriaSnapshot(`
          - heading "How emails are sent" [level=2]
          - text: Microsoft 365 sends the ERP's emails. Replies to them are not read.
          - term: Sender
          - definition: Example ERP erp@example.com
          - button "Send me a test email"
        `);
        await expect(emails.list.noMatches).toContainText("No emails match these filters.");
        await capture("email-delivery", emails.deliveryCard);

        const release = await holdServerFunctionCalls(page, emailsPath);
        await emails.sendTest.click();
        await expect(emails.sendTest).toBeFocused();
        await expect(emails.sendTest).toHaveAttribute("aria-busy", "true");
        await page.keyboard.press("Enter");
        release();
        await expect(shell.toast(testEmailToast(workEmail))).toBeVisible();
        await expect(emails.sendTest).not.toHaveAttribute("aria-busy");
        await expect(emails.sendTest).toBeFocused();
        const email = await emails.email(testEmailSubject);
        await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");
        await expect(emails.sendAgain(email), "an email that leaves in a moment").toHaveCount(0);

        const search = emails.list.textFilter("Search");
        await search.fill(`${prefix}@`);
        expect(
          await deliverEmails(request, workEmail),
          "the emails of two presses, one while the first was on its way",
        ).toHaveLength(1);
        await expect(emails.state(email)).toHaveText("Sent", byItself);
        await expect(emails.news).toHaveText(`Sent: ${testEmailSubject}, to ${person.name}.`);
        await expect(search, "what the person typed while the page read itself again").toHaveValue(
          `${prefix}@`,
        );
        await expect(search).toBeFocused();
        const sent = await readEmailTo(api, workEmail);
        expect(sent.recipients, "the person the test email went to").toEqual([
          { name: person.name, address: workEmail },
        ]);
        await expect(email).toMatchAriaSnapshot(
          emailSnapshot(sent, { state: "Sent" }, await emails.list.showsCards()),
        );
        await capture("emails-test-email-sent");
      });

      test("says why an email waits for its next try, tries it now when asked and shows it as sent by itself", async ({
        page,
        request,
        api,
        capture,
      }) => {
        test.slow();
        const emails = new EmailsPage(page);
        const shell = new AppShell(page);
        const seed: EmailSeed = {
          recipientName: "Kiran Desai",
          recipientAddress: `${emailPrefix("retry")}@example.com`,
          subject: "Approval waiting: Laptop for the Jaipur office",
        };
        const id = await queueEmail(request, seed);
        expect(await deliverEmails(request, seed.recipientAddress, "senderRefused")).toEqual([id]);
        const waiting = await readEmailTo(api, seed.recipientAddress);
        expect(waiting, "the email the service does not let the ERP send yet").toMatchObject({
          state: "waiting",
          nextTryAt: expect.any(String),
          problemCode: "email.sender-refused",
        });

        await emails.goto(`?search=${seed.recipientAddress}`);
        await emails.waitUntilInteractive();
        await expect(emails.list.status).toHaveText("Showing 1 email.");
        const email = await emails.email(seed.subject);
        await expect(email).toMatchAriaSnapshot(
          emailSnapshot(
            waiting,
            {
              state: `Waiting Tries again at ${istDateTime(waiting.nextTryAt)}`,
              problem: senderRefused,
              action: "Try now",
            },
            await emails.list.showsCards(),
          ),
        );
        await capture("email-waiting-for-its-next-try", emails.emailsCard);

        await emails.sendAgain(email).click();
        await expect(shell.toast("The email is being sent again.")).toBeVisible();
        await expect(emails.sendAgain(email)).toHaveCount(0);
        await expect(emails.subject(email)).toBeFocused();
        await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");

        expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);
        await expect(emails.state(email)).toHaveText("Sent", byItself);
        await expect(emails.subject(email)).toBeFocused();
        expect(await readEmailTo(api, seed.recipientAddress)).toMatchObject({ id, state: "sent" });
      });

      test("says why an email could not be sent, sends it again and shows it as sent by itself", async ({
        page,
        request,
        api,
        capture,
      }) => {
        test.slow();
        const emails = new EmailsPage(page);
        const shell = new AppShell(page);
        const seed: EmailSeed = {
          recipientName: "Farah Khan",
          recipientAddress: `${emailPrefix("failed")}@example.com`,
          subject: "Approval waiting: Travel to Pune",
        };
        const id = await queueEmail(request, seed);
        expect(await deliverEmails(request, seed.recipientAddress, "rejected")).toEqual([id]);
        const failed = await readEmailTo(api, seed.recipientAddress);
        expect(failed, "the email the service refused").toMatchObject({
          state: "failed",
          nextTryAt: null,
          problemCode: "email.rejected",
        });

        await emails.goto(`?search=${seed.recipientAddress}`);
        await emails.waitUntilInteractive();
        const email = await emails.email(seed.subject);
        await expect(email).toMatchAriaSnapshot(
          emailSnapshot(
            failed,
            { state: "Could not be sent", problem: rejected, action: "Send again" },
            await emails.list.showsCards(),
          ),
        );
        await capture("email-could-not-be-sent", emails.emailsCard);

        await emails.sendAgain(email).click();
        await expect(shell.toast("The email is being sent again.")).toBeVisible();
        await expect(emails.sendAgain(email)).toHaveCount(0);
        await expect(emails.subject(email)).toBeFocused();
        await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");

        expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);
        await expect(emails.state(email)).toHaveText("Sent", byItself);
        await expect(emails.emailsCard.getByText(rejected)).toHaveCount(0);
      });

      test("lists the emails and filters, sorts, pages and hides their columns", async ({
        page,
        api,
        request,
        capture,
      }, testInfo) => {
        test.slow();
        const emails = new EmailsPage(page);
        const { list } = emails;
        const prefix = emailPrefix("list");
        await seedEmails(request, prefix);
        const newest = await readEmails(api, prefix);
        expect(newest, "the emails the test queued").toHaveLength(listSeeds(prefix).length);
        const subjects = newest.map((email) => email.subject);
        const byPrefix = `?search=${prefix}`;
        const everyEmail = `Showing 1–${pageSize} of 11 emails. ${createdSort}`;

        await emails.goto();
        await emails.waitUntilInteractive();
        await expect(list.filters).toMatchAriaSnapshot(`
          - search "Filter emails":
            - group:
              - text: Search
              - group:
                - group
                - searchbox "Search"
            - group:
              - text: Sent
              - button "Sent Any"
            - group:
              - text: Created between From
              - group:
                - textbox "Created between From"
              - text: To
              - group:
                - textbox "Created between To"
              - button "Choose dates"
            - button "Apply filters"
        `);

        const search = list.textFilter("Search");
        await expect(search).toHaveAttribute("placeholder", "Subject, name or address");
        await search.fill(prefix);
        await search.press("Enter");
        await expect(page).toHaveURL((url) => url.search === byPrefix);
        await expect(search).toBeFocused();
        await expect(list.status).toHaveText(everyEmail);
        await expect(list.pageLabel).toHaveText("Page 1 of 2");
        expect(await emails.subjects()).toEqual(subjects.slice(0, pageSize));
        if (testInfo.project.name.startsWith("mobile-")) expect(await list.showsCards()).toBe(true);
        if (!(await list.showsCards())) {
          await expect(list.columnHeader("Created")).toHaveAttribute("aria-sort", "descending");
        }

        const leaving = newest.find((email) => email.state === "waiting" && email.nextTryAt === null);
        expect(leaving, "an email that leaves in a moment").toBeDefined();
        await expect(await emails.email(leaving?.subject ?? "")).toMatchAriaSnapshot(
          emailSnapshot(
            leaving as EmailRecord,
            { state: "Waiting Leaves in a moment" },
            await list.showsCards(),
          ),
        );
        expect(await emails.overflow(), "the list with every state and button").toBeLessThanOrEqual(0);
        await capture("emails", emails.emailsCard);

        await list.nextPage.click();
        await expect(page).toHaveURL((url) => url.searchParams.get("page") === "2");
        await expect(list.pageLabel).toHaveText("Page 2 of 2");
        await expect(list.status).toHaveText(`Showing 11–11 of 11 emails. ${createdSort}`);
        expect(await emails.subjects()).toEqual(subjects.slice(pageSize));
        await list.previousPage.click();
        await expect(page).toHaveURL((url) => url.search === byPrefix);
        await expect(list.pageLabel).toHaveText("Page 1 of 2");
        await list.lastPage.click();
        await expect(list.pageLabel).toHaveText("Page 2 of 2");
        await list.firstPage.click();
        await expect(page).toHaveURL((url) => url.search === byPrefix);
        await expect(list.pageLabel).toHaveText("Page 1 of 2");
        await list.choosePageSize(20);
        await expect(page).toHaveURL((url) => url.searchParams.get("size") === "20");
        await expect(list.status).toHaveText(`Showing all 11 emails. ${createdSort}`);
        expect(await emails.subjects()).toEqual(subjects);
        await list.choosePageSize(pageSize);
        await expect(page).toHaveURL((url) => url.search === byPrefix);

        await list.sortBy("Sent", "Sent, latest first");
        await expect(page).toHaveURL((url) => url.searchParams.get("sort") === "sentAt:desc");
        await expect(list.status).toHaveText(
          `Showing 1–${pageSize} of 11 emails. Sorted by Sent, latest first.`,
        );
        expect(await emails.subjects()).toEqual(await firstSubjects(api, prefix, "sentAt:desc"));
        await list.sortBy("Sent", "Sent, earliest first");
        await expect(page).toHaveURL((url) => url.searchParams.get("sort") === "sentAt:asc");
        expect(await emails.subjects()).toEqual(await firstSubjects(api, prefix, "sentAt:asc"));
        await list.sortBy("Created", "Created, latest first");
        await expect(page).toHaveURL((url) => url.search === byPrefix);
        await expect(list.status).toHaveText(everyEmail);
        await list.sortBy("Created", "Created, earliest first");
        await expect(page).toHaveURL((url) => url.searchParams.get("sort") === "queuedAt:asc");
        expect(await emails.subjects()).toEqual(subjects.toReversed().slice(0, pageSize));

        await emails.goto(byPrefix);
        await emails.waitUntilInteractive();
        await list.chooseOptions("Sent", ["Sent"]);
        await list.applyFilters.click();
        await expect(page).toHaveURL((url) => url.searchParams.getAll("sent").join() === "true");
        await expect(list.status).toHaveText(`Showing all 4 emails. ${createdSort}`);
        expect(await emails.subjects()).toEqual(
          newest.filter((email) => email.state === "sent").map((email) => email.subject),
        );
        await list.optionsFilter("Sent").click();
        await page.getByRole("menuitem", { name: "Clear choices" }).click();
        await expect(page.getByRole("menu")).toHaveCount(0);
        await list.chooseOptions("Sent", ["Not sent"]);
        await list.applyFilters.click();
        await expect(page).toHaveURL((url) => url.searchParams.getAll("sent").join() === "false");
        await expect(list.status).toHaveText(`Showing all 7 emails. ${createdSort}`);
        expect(await emails.subjects()).toEqual(
          newest.filter((email) => email.state !== "sent").map((email) => email.subject),
        );
        await expect(page).toHaveTitle("Emails · ERP-AI-Pro");
        await capture("emails-not-sent", emails.emailsCard);
        await list.filters.getByRole("link", { name: "Clear filters" }).click();
        await expect(page).toHaveURL((url) => url.pathname === emailsPath && url.search === "");
        await expect(search).toBeFocused();
        await expect(search).toHaveValue("");

        const searches = [
          { of: "an address", text: `${prefix}-03@example.com`, subject: "Approval waiting: Office chairs" },
          { of: "a name", text: `Meera ${prefix}`, subject: "3 approvals are waiting for you" },
          { of: "a subject", text: subjects[0] ?? "", subject: subjects[0] ?? "" },
        ];
        for (const { of, text, subject } of searches) {
          await search.fill(text);
          await list.applyFilters.click();
          await expect(page, `the address of a search for ${of}`).toHaveURL(
            (url) => url.searchParams.get("search") === text,
          );
          await expect(list.status, `a search for ${of}`).toHaveText("Showing 1 email.");
          expect(await emails.subjects(), `a search for ${of}`).toEqual([subject]);
        }

        await emails.goto(byPrefix);
        await emails.waitUntilInteractive();
        await list.setColumnVisible("Sent", false);
        await expect(page).toHaveURL((url) => url.searchParams.get("hide") === "sentAt");
        await expect((await list.rows()).first()).toBeVisible();
        if (await list.showsCards()) {
          await expect((await list.rows()).first().getByRole("term")).toHaveText(["To", "State", "Created"]);
        } else {
          await expect(list.columnHeader("Sent")).toHaveCount(0);
        }
        await list.setColumnVisible("Sent", true);
        await expect(page).toHaveURL((url) => url.search === byPrefix);
        if (!(await list.showsCards())) await expect(list.columnHeader("Sent")).toBeVisible();

        const createdOn = isoIndiaDate(newest[0]?.queuedAt ?? "");
        test.skip(
          newest.some((email) => isoIndiaDate(email.queuedAt) !== createdOn) ||
            isoIndiaDate(new Date().toISOString()) !== createdOn,
          "The emails or the test straddle midnight in India, so they fall on two days.",
        );
        const from = list.rangeStart("Created between");
        const to = list.rangeEnd("Created between");
        await list.rangeTrigger.click();
        const calendar = page.getByRole("dialog", { name: "Choose dates", exact: true });
        const today = calendar
          .getByRole("grid", { name: new RegExp(`^${indiaMonth.format(new Date())}`) })
          .getByRole("button", { name: new RegExp(`\\b${longIndiaDate.format(new Date())}`) });
        await today.click();
        await today.click();
        await expect(calendar).toBeHidden();
        await expect(from).toHaveValue(typedDate(createdOn));
        await expect(to).toHaveValue(typedDate(createdOn));
        await list.applyFilters.click();
        await expect(page).toHaveURL(
          (url) =>
            url.searchParams.get("createdFrom") === createdOn &&
            url.searchParams.get("createdTo") === createdOn,
        );
        await expect(list.status).toHaveText(everyEmail);

        await to.fill(typedDate(dayBefore(createdOn)));
        await list.applyFilters.click();
        await expect(to).toBeFocused();
        await expect(to).toHaveAttribute("aria-invalid", "true");
        await expect(list.filters).toContainText("The end date is before the start date.");
        await expect(page).toHaveURL((url) => url.searchParams.get("createdTo") === createdOn);
        await capture("emails-refused-range", list.filters);

        await from.fill(typedDate(dayBefore(createdOn)));
        await expect(list.filters).not.toContainText("The end date is before the start date.");
        await list.applyFilters.click();
        await expect(list.noMatches).toContainText("No emails match these filters.");
        await expect(list.status).toHaveText("No emails to show.");
        await expect(page).toHaveTitle("Emails · ERP-AI-Pro");
        await capture("emails-no-matches", emails.emailsCard);
        await list.noMatches.getByRole("link", { name: "Clear filters" }).click();
        await expect(page).toHaveURL((url) => url.pathname === emailsPath && url.search === "");
        await expect(search).toHaveValue("");
        await expect(from).toHaveValue("");
      });
    });
  }

  test("moves focus to an email's subject when the page's own reading takes away the button that held it", async ({
    page,
    api,
    request,
  }) => {
    test.slow();
    const emails = new EmailsPage(page);
    const prefix = emailPrefix("focus");
    const pressed: EmailSeed = {
      recipientName: "Neha Joshi",
      recipientAddress: `${prefix}-pressed@example.com`,
      subject: "Approval waiting: Printer toner",
    };
    const focused: EmailSeed = {
      recipientName: "Arjun Mehta",
      recipientAddress: `${prefix}-focused@example.com`,
      subject: "Approval waiting: Office chairs",
    };
    await queueEmail(request, pressed);
    const focusedId = await queueEmail(request, focused);
    for (const { recipientAddress } of [pressed, focused]) {
      await deliverEmails(request, recipientAddress, "rejected");
    }

    await emails.goto(`?search=${prefix}`);
    await emails.waitUntilInteractive();
    await emails.sendAgain(await emails.email(pressed.subject)).click();
    await expect(emails.state(await emails.email(pressed.subject))).toHaveText("Waiting Leaves in a moment");

    const email = await emails.email(focused.subject);
    await emails.sendAgain(email).focus();
    const sentAgainElsewhere = await api.post(sendEmailAgainApi(focusedId));
    expect(sentAgainElsewhere.status(), "the email sent again elsewhere").toBe(200);
    expect(await deliverEmails(request, focused.recipientAddress)).toEqual([focusedId]);

    await expect(emails.state(email)).toHaveText("Sent", byItself);
    await expect(emails.sendAgain(email)).toHaveCount(0);
    await expect(emails.subject(email)).toBeFocused();
  });

  test("moves focus to the heading of the list when the email sent again leaves the emails not sent", async ({
    page,
    request,
  }) => {
    test.slow();
    const emails = new EmailsPage(page);
    const { id, seed } = await seedRejected(request, "leaving");

    await emails.goto(`?search=${seed.recipientAddress}&sent=false`);
    await emails.waitUntilInteractive();
    const email = await emails.email(seed.subject);
    await emails.sendAgain(email).click();
    await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");
    await expect(emails.subject(email)).toBeFocused();

    expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);
    await expect(emails.list.noMatches).toBeVisible(byItself);
    await expect(emails.emailsHeading).toBeFocused();
  });

  test("tells a person who does not see the list how each try of an email ended", async ({
    page,
    api,
    request,
  }) => {
    test.slow();
    const emails = new EmailsPage(page);
    const { seed } = await seedRejected(request, "news");
    const named = `${seed.subject}, to ${seed.recipientName}.`;

    await emails.goto(`?search=${seed.recipientAddress}`);
    await emails.waitUntilInteractive();
    await expect(emails.news).toHaveRole("status");
    await expect(emails.news).toBeEmpty();
    const email = await emails.email(seed.subject);
    const sendAgain = async (answer: MailServiceAnswer) => {
      await emails.sendAgain(email).click();
      await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");
      await expect(emails.news, "the news of the try before").toBeEmpty();
      expect(await deliverEmails(request, seed.recipientAddress, answer)).toHaveLength(1);
    };

    await sendAgain("rejected");
    await expect(emails.news).toHaveText(`Could not be sent: ${named} ${rejected}`, byItself);

    await sendAgain("senderRefused");
    const { nextTryAt } = await readEmailTo(api, seed.recipientAddress);
    await expect(emails.news).toHaveText(
      `Waiting: ${named} Tries again at ${istDateTime(nextTryAt)}. ${senderRefused}`,
      byItself,
    );

    await sendAgain("taken");
    await expect(emails.news).toHaveText(`Sent: ${named}`, byItself);
  });

  test("tells a person who does not see the list about a second test email that ends like the first", async ({
    page,
    context,
    request,
  }) => {
    test.slow();
    const emails = new EmailsPage(page);
    const workEmail = `${emailPrefix("news-test")}@example.com`;
    const { person } = await signIn(context.request, "administrator", workEmail);

    await emails.goto(`?search=${workEmail}`);
    await emails.waitUntilInteractive();
    for (const { order, shown } of [
      { order: "first", shown: "Showing 1 email." },
      { order: "second", shown: `Showing all 2 emails. ${createdSort}` },
    ]) {
      await emails.sendTest.click();
      await expect(emails.list.status).toHaveText(shown);
      await expect(emails.news, `the news while the ${order} test email leaves`).toBeEmpty();
      expect(await deliverEmails(request, workEmail), `the ${order} test email`).toHaveLength(1);
      await expect(emails.news).toHaveText(`Sent: ${testEmailSubject}, to ${person.name}.`, byItself);
    }
  });

  test("reads the emails again by itself after a reading its API did not answer", async ({
    page,
    request,
  }) => {
    test.skip(!offlineBaseURL, "There is no web instance without an API to answer a reading.");
    test.slow();
    const emails = new EmailsPage(page);
    const { id, seed } = await seedRejected(request, "repaired");

    await emails.goto(`?search=${seed.recipientAddress}`);
    await emails.waitUntilInteractive();
    const email = await emails.email(seed.subject);
    await emails.sendAgain(email).click();
    await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");

    const release = await answerReadingsWithoutTheApi(page);
    await expect(emails.emailsUnavailable).toBeVisible(byItself);
    await expect(emails.deliveryUnavailable).toBeVisible();
    await release();
    expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);

    await expect(emails.state(email)).toHaveText("Sent", byItself);
    await expect(emails.deliveryUnavailable).toHaveCount(0);
  });

  test.describe("while the network is away", () => {
    // Chromium logs each fetch of the shell that the missing network ends.
    test.use({ expectedConsoleError: /^Failed to load resource: net::ERR_INTERNET_DISCONNECTED$/ });

    test("keeps the page and reads the emails again once the network is back", async ({
      page,
      context,
      request,
    }) => {
      const emails = new EmailsPage(page);
      const { id, seed } = await seedRejected(request, "network");

      await page.clock.install();
      const renewed = sessionRenewed(page);
      await emails.goto(`?search=${seed.recipientAddress}`);
      await emails.waitUntilInteractive();
      await renewed;
      const email = await emails.email(seed.subject);
      await emails.sendAgain(email).click();
      await expect(emails.state(email)).toHaveText("Waiting Leaves in a moment");

      await context.setOffline(true);
      await page.clock.fastForward(6_000);
      await context.setOffline(false);
      expect(await deliverEmails(request, seed.recipientAddress)).toEqual([id]);
      await page.clock.fastForward(6_000);

      await expect(emails.state(email)).toHaveText("Sent");
    });
  });
});
