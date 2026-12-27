import { randomUUID } from "node:crypto";

import { addUnverifiedSessionCookie } from "../../../fixtures/sign-in";
import { offlineBaseURL } from "../../../fixtures/targets";
import { expect, forEachTheme, test } from "../../../fixtures/test";
import { sessionRenewed } from "../../../pages/identity/auth/session.page";
import { EditClientPage } from "../../../pages/clients/core/client-form.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { ClientsPage, editClientPath } from "../../../pages/clients/core/clients.page";
import {
  EditEngagementPage,
  editEngagementPath,
  NewEngagementPage,
  newEngagementPath,
} from "../../../pages/clients/core/engagement-form.page";
import { EngagementPage, engagementPath } from "../../../pages/clients/core/engagement.page";
import { clientsFileColumns, ImportClientsPage } from "../../../pages/clients/core/import-clients.page";

test.describe("clients without the API", () => {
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

  forEachTheme("explains that the list is unavailable and offers no filters", async ({ page, capture }) => {
    const listPage = new ClientsPage(page);
    const renewal = sessionRenewed(page);
    await listPage.goto();
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("Clients · ERP-AI-Pro");
    await expect(listPage.listCard).toBeVisible();
    await expect(listPage.unavailable).toHaveRole("status");
    await expect(listPage.unavailable).toContainText("Clients are not available.");
    await expect(listPage.unavailable).toContainText("The API did not respond.");
    await expect(listPage.list.filters).toHaveCount(0);
    await expect(listPage.list.table).toHaveCount(0);
    await expect(listPage.list.cardList).toHaveCount(0);
    await expect(listPage.addLink).toBeVisible();
    await expect(listPage.importLink).toBeVisible();
    await capture("clients-unavailable");
  });

  forEachTheme("offers no file to choose while it cannot be checked", async ({ page, capture }) => {
    const importPage = new ImportClientsPage(page);
    const renewal = sessionRenewed(page);
    await importPage.goto();
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("Add clients from a file · ERP-AI-Pro");
    await expect(importPage.unavailable).toHaveRole("status");
    await expect(importPage.unavailable).toContainText("A file cannot be checked right now.");
    await expect(importPage.unavailable).toContainText(
      "The lists of States, countries and currencies are not available. Try again later.",
    );
    await expect(importPage.chooser).toHaveCount(0);
    await expect(importPage.columns.getByRole("term")).toHaveText([...clientsFileColumns]);
    await capture("import-clients-unavailable");
  });

  forEachTheme("explains that a client's details are not available", async ({ page, capture }) => {
    const clientPage = new ClientPage(page);
    const renewal = sessionRenewed(page);
    await clientPage.goto(randomUUID());
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("Client · ERP-AI-Pro");
    await expect(clientPage.heading).toHaveText("Client");
    await expect(clientPage.unavailable).toHaveRole("status");
    await expect(clientPage.unavailable).toContainText("This client's details are not available.");
    await expect(clientPage.unavailable).toContainText("The API did not respond.");
    await expect(clientPage.details).toHaveCount(0);
    await expect(clientPage.actions).toHaveCount(0);
    await expect(clientPage.historyOrItsLoading).toHaveCount(0);
    await capture("client-unavailable");
  });

  forEachTheme("offers no form for a client it cannot read", async ({ page, capture }) => {
    const editPage = new EditClientPage(page);
    const renewal = sessionRenewed(page);
    await page.goto(editClientPath(randomUUID()));
    await expect(editPage.heading).toHaveText("Edit a client");
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("Edit a client · ERP-AI-Pro");
    await expect(editPage.unavailable).toHaveRole("status");
    await expect(editPage.unavailable).toContainText("This client's details are not available.");
    await expect(editPage.unavailable).toContainText("The API did not respond.");
    await expect(editPage.form).toHaveCount(0);
    await capture("edit-client-unavailable");
  });

  forEachTheme("explains that the details of a contract are not available", async ({ page, capture }) => {
    const contractPage = new EngagementPage(page);
    const renewal = sessionRenewed(page);
    await page.goto(engagementPath(randomUUID(), randomUUID()));
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);

    await expect(page).toHaveTitle("Contract · ERP-AI-Pro");
    await expect(contractPage.heading).toHaveText("Contract");
    await expect(contractPage.unavailable).toHaveRole("status");
    await expect(contractPage.unavailable).toContainText("The details of this contract are not available.");
    await expect(contractPage.unavailable).toContainText("The API did not respond.");
    await expect(contractPage.details).toHaveCount(0);
    await expect(contractPage.actions).toHaveCount(0);
    await expect(contractPage.files.card).toHaveCount(0);
    await expect(contractPage.historyOrItsLoading).toHaveCount(0);
    await capture("engagement-unavailable");
  });

  forEachTheme("offers no form for a contract or a client it cannot read", async ({ page, capture }) => {
    const newPage = new NewEngagementPage(page);
    const editPage = new EditEngagementPage(page);
    const renewal = sessionRenewed(page);
    await page.goto(newEngagementPath(randomUUID()));
    expect((await renewal).status(), "the renewal the page sends without its API").toBe(500);
    await expect(page).toHaveTitle("Add a contract · ERP-AI-Pro");
    await expect(newPage.unavailable).toHaveRole("status");
    await expect(newPage.unavailable).toContainText("This client's details are not available.");
    await expect(newPage.unavailable).toContainText("The API did not respond.");
    await expect(newPage.form).toHaveCount(0);
    await capture("new-engagement-unavailable");

    await page.goto(editEngagementPath(randomUUID(), randomUUID()));
    await expect(editPage.unavailable).toHaveRole("status");
    await expect(editPage.unavailable).toContainText("The details of this contract are not available.");
    await expect(editPage.unavailable).toContainText("The API did not respond.");
    await expect(editPage.form).toHaveCount(0);
    await capture("edit-engagement-unavailable");
  });
});
