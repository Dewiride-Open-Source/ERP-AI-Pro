import { expect, type Locator, type Page } from "@playwright/test";

import { DataTableRegion } from "../../shared/lists/data-table.page";

export const notesPath = "/samples/notebook/notes";

export const notesApi = "/api/samples/notebook/notes";

export class NotesPage {
  readonly heading: Locator;
  readonly listCard: Locator;
  readonly list: DataTableRegion;
  readonly headerLink: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole("heading", { name: "Notes", level: 1 });
    this.listCard = page.getByTestId("notes-list-card");
    this.list = new DataTableRegion(page, this.listCard);
    this.headerLink = page.getByRole("banner").getByRole("link", { name: "Open the notes" });
  }

  // The list's controls work only through React, so they mark themselves as rendering the server's state until the page hydrates.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }
}
