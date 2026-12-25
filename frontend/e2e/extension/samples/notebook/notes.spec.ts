import { randomUUID } from "node:crypto";

import {
  employeeNavigation,
  expectMissingPage,
  pageSearchMatches,
  pageSearchResultsSnapshot,
  primaryNavigationSnapshot,
  registeredNavigation,
  startPageSnapshot,
  type RegisteredNavigation,
} from "../../../fixtures/navigation";
import { uniquePrefix } from "../../../fixtures/records/person-records";
import { addUnverifiedSessionCookie } from "../../../fixtures/sign-in";
import { gatedBaseURL, offlineBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, signedInApi, test } from "../../../fixtures/test";
import { homePath, StartPage } from "../../../pages/platform/home/start.page";
import { notesApi, NotesPage, notesPath } from "../../../pages/samples/notebook/notes.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const navigation: readonly RegisteredNavigation[] = [
  ...registeredNavigation,
  {
    area: "Samples",
    title: "Notes",
    href: notesPath,
    description: "Read the notes of everyone.",
    employees: false,
  },
];

const welcome = /^Welcome, /;

test.describe("a module of another source folder", () => {
  test.describe("for a person who holds its permission", () => {
    test.use({ persona: "administrator" });

    forEachTheme(
      "stands beside the Community's on the start page, in the menu, in the page search and in the header",
      async ({ page, capture }) => {
        const shell = new AppShell(page);
        const notes = new NotesPage(page);
        const query = "notes of everyone";
        await new StartPage(page).goto();
        await shell.waitUntilInteractive();

        await expect(shell.main).toMatchAriaSnapshot(startPageSnapshot(navigation, welcome));
        await expect(shell.primaryNavigation).toMatchAriaSnapshot(primaryNavigationSnapshot(navigation));
        await expect(notes.headerLink).toBeVisible();
        await expect(shell.themeToggle).toBeVisible();
        await capture("start");

        await shell.searchButton.click();
        await shell.paletteSearch.fill(query);
        await expect(shell.paletteResults).toMatchAriaSnapshot(
          pageSearchResultsSnapshot(pageSearchMatches(query, navigation)),
        );
        await shell.paletteOption("Notes").click();
        await expect(page).toHaveURL((url) => url.pathname === notesPath);
        await expect(page).toHaveTitle("Notes · ERP-AI-Pro");
        await expect(notes.heading).toBeVisible();
        await expect(shell.navigationLink("Notes")).toHaveAttribute("aria-current", "page");
      },
    );

    forEachTheme("opens from the header and lists what its own API holds", async ({ page, capture }) => {
      const shell = new AppShell(page);
      const notes = new NotesPage(page);
      const name = `${uniquePrefix("notebook")} Read by everyone`;
      const added = await signedInApi(page.context()).post(notesApi, {
        headers: { "Idempotency-Key": randomUUID() },
        data: { name },
      });
      expect(added.status(), "the addition of a note").toBe(201);
      await new StartPage(page).goto();
      await shell.waitUntilInteractive();

      await notes.headerLink.click();
      await expect(notes.heading).toBeVisible();
      await notes.waitUntilInteractive();
      await notes.list.textFilter("Name").fill(name);
      await notes.list.applyFilters.click();
      await expect(notes.list.status).toHaveText("Showing 1 note.");
      await expect.poll(() => notes.list.titles()).toEqual([name]);

      // The width of the page is styled in the Community's folder and the width of the card in the module's, which no other file
      // asks for, so both folders' class names reached the stylesheet.
      await expect(shell.main).not.toHaveCSS("max-width", "none");
      await expect(notes.listCard).toHaveCSS("max-width", "896px");
      await capture("notes");
    });
  });

  test.describe("for an employee", () => {
    forEachTheme(
      "shows neither its entry nor its control, and its page says they have no access",
      async ({ page, capture }) => {
        const shell = new AppShell(page);
        const notes = new NotesPage(page);
        await new StartPage(page).goto();
        await shell.waitUntilInteractive();

        await expect(shell.primaryNavigation).toMatchAriaSnapshot(
          primaryNavigationSnapshot(employeeNavigation),
        );
        await expect(shell.navigationLink("Notes")).toHaveCount(0);
        await expect(notes.headerLink).toHaveCount(0);
        await expect(shell.themeToggle).toBeVisible();

        await page.goto(notesPath);
        await expect(
          page.getByRole("heading", { name: "You do not have access to this page", level: 1 }),
        ).toBeVisible();
        await expect(notes.listCard).toHaveCount(0);
        await capture("notes-no-access");
      },
    );
  });

  test.describe("without the API", () => {
    test.skip(
      !offlineBaseURL,
      "E2E_OFFLINE_BASE_URL is not set and Playwright did not start the offline web instance",
    );
    test.use({
      baseURL: offlineBaseURL ?? "",
      persona: null,
      expectedConsoleError: /the server responded with a status of 500|Minified React error #441;/,
    });
    test.beforeEach(async ({ context }) => {
      await addUnverifiedSessionCookie(context, offlineBaseURL ?? "");
    });

    forEachTheme(
      "loses its control, which reads its own API, and keeps the page, the menu and the other controls",
      async ({ page, capture }) => {
        const shell = new AppShell(page);
        const load = await page.goto(homePath);
        expect(load?.status(), "the page, which the server renders without its control").toBe(200);
        await shell.waitUntilInteractive();

        await expect(shell.main).toMatchAriaSnapshot(startPageSnapshot(navigation, "Welcome"));
        await expect(shell.primaryNavigation).toMatchAriaSnapshot(primaryNavigationSnapshot(navigation));
        await expect(shell.themeToggle).toBeVisible();
        await expect(new NotesPage(page).headerLink).toHaveCount(0);
        await capture("start-without-api");
      },
    );
  });

  test.describe("with every module disabled", () => {
    test.skip(
      !gatedBaseURL,
      "E2E_GATED_BASE_URL is not set and Playwright did not start the gated web instance",
    );
    test.use({
      baseURL: gatedBaseURL ?? "",
      persona: "administrator",
      expectedConsoleError: /the server responded with a status of 404/,
    });

    forEachTheme(
      "shows neither its entry nor its control and answers not found for its page",
      async ({ page, capture }) => {
        const shell = new AppShell(page);
        await expectMissingPage(page, notesPath);

        await expect(shell.primaryNavigation.getByRole("link")).toHaveText(["Home"]);
        await expect(new NotesPage(page).headerLink).toHaveCount(0);
        await expect(shell.themeToggle).toBeVisible();
        await capture("notes-disabled");
      },
    );
  });
});
