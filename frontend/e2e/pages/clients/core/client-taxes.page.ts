import { expect, type Locator, type Page } from "@playwright/test";

import { clientPath } from "./clients.page";

export type DeductionChoice =
  "Technical services" | "Professional services" | "Work under a contract" | "Nothing";

// The taxes of a client, a card of the client's page.
export class ClientTaxes {
  readonly card: Locator;
  readonly heading: Locator;
  readonly gst: Locator;
  readonly treatment: Locator;
  readonly letterMissing: Locator;
  readonly registrationLink: Locator;
  readonly deduction: Locator;
  readonly chosen: Locator;
  readonly changeButton: Locator;
  readonly dialog: Locator;
  readonly summary: Locator;
  readonly choices: Locator;
  readonly save: Locator;
  readonly cancel: Locator;
  readonly close: Locator;

  constructor(private readonly page: Page) {
    this.card = page.getByTestId("client-taxes");
    this.heading = this.card.getByRole("heading", { name: "Taxes", level: 2 });
    this.gst = page.getByTestId("client-gst");
    this.treatment = page.getByTestId("client-gst-treatment");
    this.letterMissing = page.getByTestId("client-gst-letter-missing");
    this.registrationLink = this.gst.getByRole("link", { name: "Open the company's GST registration" });
    this.deduction = page.getByTestId("client-deduction");
    this.chosen = page.getByTestId("client-deduction-chosen");
    this.changeButton = page.getByTestId("client-deduction-change");
    this.dialog = page.getByRole("dialog").filter({ has: page.getByTestId("client-deduction-form") });
    this.summary = this.dialog.locator("[data-slot='alert']");
    this.choices = this.dialog.getByRole("radiogroup", { name: "This client holds back tax for" });
    this.save = this.dialog.getByTestId("client-deduction-save");
    this.cancel = this.dialog.getByRole("button", { name: "Cancel" });
    this.close = this.dialog.getByRole("button", { name: "Close" });
  }

  choice(label: DeductionChoice): Locator {
    return this.choices.getByRole("radio", { name: label, exact: true });
  }

  // A toast shows before the page a save refreshes has arrived, so a test that goes on through the API, or leaves the page,
  // waits for the whole answer of the save.
  async saved(clientId: string, save: () => Promise<void>): Promise<void> {
    const answered = this.page.waitForEvent(
      "requestfinished",
      (request) =>
        request.method() === "POST" &&
        new URL(request.url()).pathname === clientPath(clientId) &&
        request.headers()["next-action"] !== undefined,
    );
    await save();
    await answered;
    await expect(this.dialog).toBeHidden();
  }
}
