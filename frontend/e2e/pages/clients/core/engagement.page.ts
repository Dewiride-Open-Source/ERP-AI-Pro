import { expect, type Locator, type Page } from "@playwright/test";

import { RecordFilesCard } from "../../platform/attachments/record-files.page";
import { shownRows, type ShownRow } from "../../shared/lists/searched-list.page";

import { clientPath } from "./clients.page";

export function engagementPath(clientId: string, engagementId: string): string {
  return `${clientPath(clientId)}/engagements/${engagementId}`;
}

// The page of one contract with a client.
export class EngagementPage {
  readonly heading: Locator;
  readonly client: Locator;
  readonly state: Locator;
  readonly details: Locator;
  readonly amounts: Locator;
  readonly responsibleInactive: Locator;
  readonly actions: Locator;
  readonly edit: Locator;
  readonly deleteAction: Locator;
  readonly deleteError: Locator;
  readonly files: RecordFilesCard;
  readonly history: Locator;
  readonly historyOrItsLoading: Locator;
  readonly changes: Locator;
  readonly unavailable: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole("main").getByRole("heading", { level: 1 });
    this.client = page.getByTestId("engagement-client");
    this.state = page.getByTestId("engagement-state");
    this.details = page.getByTestId("engagement-details");
    this.amounts = page.getByTestId("engagement-amounts");
    this.responsibleInactive = page.getByTestId("responsible-inactive");
    this.actions = page.getByTestId("engagement-actions");
    this.edit = page.getByTestId("engagement-edit");
    this.deleteAction = page.getByTestId("engagement-delete-action");
    this.deleteError = page.getByTestId("engagement-delete-error");
    this.files = new RecordFilesCard(page, "Signed agreement");
    this.history = page.getByTestId("record-history");
    this.historyOrItsLoading = this.history.or(page.getByTestId("record-history-loading"));
    this.changes = this.history.getByTestId("audit-change-summary");
    this.unavailable = page.getByTestId("engagement-unavailable");
  }

  async goto(clientId: string, engagementId: string): Promise<void> {
    await this.page.goto(engagementPath(clientId, engagementId));
    await expect(this.heading).toBeVisible();
    await this.waitUntilInteractive();
  }

  // The files stream in after the rest of the page, their buttons with them, and every button of the page is disabled in the
  // server's HTML until React hydrates it.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.files.loading).toHaveCount(0);
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  detail(label: string): Locator {
    return this.details
      .getByRole("term")
      .filter({ hasText: new RegExp(`^${label}$`) })
      .locator("xpath=following-sibling::dd");
  }

  rates(): Promise<ShownRow[]> {
    return shownRows(this.amounts, "Designation");
  }

  milestones(): Promise<ShownRow[]> {
    return shownRows(this.amounts, "Milestone");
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
