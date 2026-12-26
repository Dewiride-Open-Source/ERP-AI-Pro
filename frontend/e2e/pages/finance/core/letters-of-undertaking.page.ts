import { expect, type Locator, type Page } from "@playwright/test";

// The company's letters of undertaking, a card of the page of its GST registration.
export class LettersOfUndertaking {
  readonly card: Locator;
  readonly heading: Locator;
  readonly needNumber: Locator;
  readonly missingThisYear: Locator;
  readonly empty: Locator;
  readonly years: Locator;
  readonly addButton: Locator;
  readonly dialog: Locator;
  readonly summary: Locator;
  readonly year: Locator;
  readonly number: Locator;
  readonly save: Locator;
  readonly cancel: Locator;
  readonly close: Locator;

  constructor(private readonly page: Page) {
    this.card = page.getByTestId("letters-card");
    this.heading = this.card.getByRole("heading", { name: "Letters of undertaking (LUT)", level: 2 });
    this.needNumber = page.getByTestId("letters-need-number");
    this.missingThisYear = page.getByTestId("letter-missing");
    this.empty = page.getByTestId("letters-empty");
    this.years = this.card.getByTestId("letter-year");
    this.addButton = page.getByTestId("letters-add");
    this.dialog = page.getByRole("dialog").filter({ has: page.getByTestId("letter-form") });
    this.summary = this.dialog.locator("[data-slot='alert']");
    this.year = this.dialog.getByRole("combobox", { name: "Financial year" });
    this.number = this.dialog.getByRole("textbox", { name: "LUT number" });
    this.save = this.dialog.getByTestId("letter-save");
    this.cancel = this.dialog.getByRole("button", { name: "Cancel" });
    this.close = this.dialog.getByRole("button", { name: "Close" });
  }

  letter(year: string): Locator {
    return this.card
      .getByTestId("letter")
      .filter({ has: this.page.getByTestId("letter-year").getByText(year, { exact: true }) });
  }

  numberOf(year: string): Locator {
    return this.letter(year).getByTestId("letter-number");
  }

  change(year: string): Locator {
    return this.letter(year).getByRole("button", { name: `Change the LUT for ${year}`, exact: true });
  }

  delete(year: string): Locator {
    return this.letter(year).getByRole("button", { name: `Delete the LUT for ${year}`, exact: true });
  }

  refusal(year: string): Locator {
    return this.letter(year).getByTestId("letter-delete-error");
  }

  yearOption(year: string): Locator {
    return this.page.getByRole("option", { name: year, exact: true });
  }

  async answer(year: string, button: "Delete" | "Keep the LUT"): Promise<void> {
    const question = this.page.getByRole("alertdialog", { name: `Delete the LUT for ${year}?` });
    await expect(question).toBeVisible();
    await question.getByRole("button", { name: button, exact: true }).click();
    await expect(question).toBeHidden();
  }
}
