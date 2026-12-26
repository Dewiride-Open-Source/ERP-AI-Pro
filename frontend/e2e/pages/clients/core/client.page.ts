import { expect, type Locator, type Page } from "@playwright/test";

import { clientPath } from "./clients.page";

export class ClientPage {
  readonly heading: Locator;
  readonly header: Locator;
  readonly status: Locator;
  readonly details: Locator;
  readonly actions: Locator;
  readonly edit: Locator;
  readonly statusAction: Locator;
  readonly statusError: Locator;
  readonly deleteAction: Locator;
  readonly deleteError: Locator;
  readonly history: Locator;
  readonly historyOrItsLoading: Locator;
  readonly historyLink: Locator;
  readonly unavailable: Locator;
  private readonly loadingParts: Locator;

  constructor(private readonly page: Page) {
    const main = page.getByRole("main");
    this.heading = main.getByRole("heading", { level: 1 });
    this.header = main.locator("header").first();
    this.status = page.getByTestId("client-status");
    this.details = page.getByTestId("client-details");
    this.actions = page.getByTestId("client-actions");
    this.edit = page.getByTestId("client-edit");
    this.statusAction = page.getByTestId("client-status-action");
    this.statusError = page.getByTestId("client-status-error");
    this.deleteAction = page.getByTestId("client-delete-action");
    this.deleteError = page.getByTestId("client-delete-error");
    this.history = page.getByTestId("record-history");
    // The history streams in after the rest of the page, so a page that shows it holds either the history or its loading
    // state from the moment its heading shows.
    this.historyOrItsLoading = page
      .getByTestId("record-history")
      .or(page.getByTestId("record-history-loading"));
    this.historyLink = page.getByTestId("record-history-link");
    this.unavailable = page.getByTestId("client-unavailable");
    this.loadingParts = page
      .getByTestId("client-engagements-loading")
      .or(page.getByTestId("client-contacts-loading"))
      .or(page.getByTestId("client-taxes-loading"));
  }

  async goto(id: string): Promise<void> {
    await this.page.goto(clientPath(id));
    await expect(this.heading).toBeVisible();
    await this.waitUntilInteractive();
  }

  // Every button that opens a dialog is disabled in the server's HTML and marks itself as rendering that state until React
  // hydrates it, when its dialog can open. The taxes, the contact people and the contracts stream in after the rest of the
  // page, their buttons with them.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.loadingParts).toHaveCount(0);
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  detail(label: string): Locator {
    return this.details
      .getByRole("term")
      .filter({ hasText: new RegExp(`^${label}$`) })
      .locator("xpath=following-sibling::dd");
  }

  confirmation(title: string): Locator {
    return this.page.getByRole("alertdialog", { name: title });
  }

  async answer(title: string, button: string): Promise<void> {
    const dialog = this.confirmation(title);
    await expect(dialog).toBeVisible();
    await dialog.getByRole("button", { name: button, exact: true }).click();
    await expect(dialog).toBeHidden();
  }
}
