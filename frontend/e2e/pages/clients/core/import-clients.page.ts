import { expect, type Locator, type Page } from "@playwright/test";

import { csvFile, FileImportPage, type CsvFile } from "../../shared/imports/file-import.page";

import { importClientsPath } from "./clients.page";

export const clientsFileColumns = [
  "Kind of client",
  "GST number",
  "Legal name",
  "Trade name",
  "Address line 1",
  "Address line 2",
  "City",
  "State",
  "PIN or postal code",
  "Country",
  "Email for invoices",
  "Phone",
  "Currency",
  "Payment due, in days",
  "TAN",
  "Tax held back (TDS)",
] as const;

export type ClientsFileColumn = (typeof clientsFileColumns)[number];

export type ClientLine = Readonly<Partial<Record<ClientsFileColumn, string>>>;

export function clientsCsv(
  name: string,
  clients: readonly ClientLine[],
  columns: readonly ClientsFileColumn[] = clientsFileColumns,
): CsvFile {
  return csvFile(name, [
    csvLine(columns),
    ...clients.map((client) => csvLine(columns.map((column) => client[column] ?? ""))),
  ]);
}

export class ImportClientsPage extends FileImportPage {
  readonly heading: Locator;
  readonly columns: Locator;
  readonly added: Locator;
  readonly known: Locator;
  readonly outcomeLink: Locator;
  readonly unavailable: Locator;

  constructor(page: Page) {
    super(page, "client");
    this.heading = page.getByRole("main").getByRole("heading", { name: "Add clients from a file", level: 1 });
    this.columns = page.getByTestId("client-file-columns").locator("dl");
    this.added = page.getByTestId("client-file-added");
    this.known = page.getByTestId("client-file-known");
    this.outcomeLink = this.outcome.getByRole("link", { name: "Open the clients", exact: true });
    this.unavailable = page.getByTestId("client-import-unavailable");
  }

  async goto(): Promise<void> {
    await this.page.goto(importClientsPath);
    await expect(this.heading).toBeVisible();
    await this.waitUntilInteractive();
  }
}

function csvLine(cells: readonly string[]): string {
  return cells.map((cell) => (/[",\r\n]/.test(cell) ? `"${cell.replaceAll('"', '""')}"` : cell)).join(",");
}
