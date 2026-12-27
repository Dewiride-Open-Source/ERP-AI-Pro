import { expect, type Locator, type Page } from "@playwright/test";

import { FileImportPage } from "../../shared/imports/file-import.page";

import { importExchangeRatesPath } from "./exchange-rates.page";

export class ImportExchangeRatesPage extends FileImportPage {
  readonly heading: Locator;
  readonly columns: Locator;
  readonly rows: Locator;
  readonly outcomeLink: Locator;

  constructor(page: Page) {
    super(page, "exchange-rate");
    this.heading = page.getByRole("main").getByRole("heading", { name: "Import rates", level: 1 });
    this.columns = this.chooser.locator("dl");
    this.rows = page.getByTestId("exchange-rate-file-rows");
    this.outcomeLink = this.outcome.getByRole("link", { name: "Open the rates of this file", exact: true });
  }

  async goto(): Promise<void> {
    await this.page.goto(importExchangeRatesPath);
    await expect(this.heading).toBeVisible();
  }
}
