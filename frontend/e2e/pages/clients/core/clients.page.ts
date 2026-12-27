import { expect, type Locator, type Page } from "@playwright/test";

import { DataTableRegion } from "../../shared/lists/data-table.page";

export const clientsPath = "/clients/core/clients";

export const newClientPath = `${clientsPath}/new`;

export const importClientsPath = `${clientsPath}/import`;

export function clientPath(id: string): string {
  return `${clientsPath}/${id}`;
}

export function editClientPath(id: string): string {
  return `${clientPath(id)}/edit`;
}

export class ClientsPage {
  readonly heading: Locator;
  readonly listCard: Locator;
  readonly list: DataTableRegion;
  readonly addLink: Locator;
  readonly importLink: Locator;
  readonly unavailable: Locator;

  constructor(private readonly page: Page) {
    const main = page.getByRole("main");
    this.heading = main.getByRole("heading", { name: "Clients", level: 1, exact: true });
    this.listCard = page.getByTestId("clients-list-card");
    this.list = new DataTableRegion(page, this.listCard);
    this.addLink = main.getByRole("link", { name: "Add a client", exact: true });
    this.importLink = main.getByRole("link", { name: "Add from a file", exact: true });
    this.unavailable = page.getByTestId("clients-unavailable");
  }

  async goto(query = ""): Promise<void> {
    await this.page.goto(`${clientsPath}${query}`);
    await expect(this.heading).toBeVisible();
  }

  // The list's controls work only through React, so they are disabled in the server's HTML and mark themselves as rendering
  // that state until the page hydrates.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  // The list renders its clients twice, as a table and as cards, and shows one of them by the width of its card.
  row(name: string): Locator {
    return this.list.tableRows
      .or(this.list.cards)
      .filter({ visible: true })
      .filter({ has: this.page.getByTestId("client-name").getByText(name, { exact: true }) });
  }

  nameLink(name: string): Locator {
    return this.row(name).getByRole("link", { name, exact: true });
  }

  // A client's trade name stands under its legal name in the same cell, so the names are read from their links.
  async names(): Promise<string[]> {
    return (await this.list.rows()).getByTestId("client-name").allInnerTexts();
  }
}
