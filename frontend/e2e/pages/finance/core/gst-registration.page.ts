import { expect, type Locator, type Page, type Request } from "@playwright/test";

export const gstRegistrationPath = "/finance/core/gst-registration";

// A Server Function call is a POST to the page that renders the form.
export function isRegistrationSave(request: Request): boolean {
  return (
    request.method() === "POST" &&
    new URL(request.url()).pathname === gstRegistrationPath &&
    request.headers()["next-action"] !== undefined
  );
}

export class GstRegistrationPage {
  readonly heading: Locator;
  readonly unavailable: Locator;
  readonly card: Locator;
  readonly number: Locator;
  readonly missing: Locator;
  readonly changeButton: Locator;
  readonly dialog: Locator;
  readonly summary: Locator;
  readonly gstin: Locator;
  readonly save: Locator;
  readonly cancel: Locator;
  readonly close: Locator;

  constructor(private readonly page: Page) {
    const main = page.getByRole("main");
    this.heading = main.getByRole("heading", { level: 1 });
    this.unavailable = page.getByTestId("gst-registration-unavailable");
    this.card = page.getByTestId("gst-number-card");
    this.number = page.getByTestId("gst-number");
    this.missing = page.getByTestId("gst-number-missing");
    this.changeButton = page.getByTestId("gst-number-change");
    this.dialog = page.getByRole("dialog").filter({ has: page.getByTestId("gst-number-form") });
    this.summary = this.dialog.locator("[data-slot='alert']");
    this.gstin = this.dialog.getByRole("textbox", { name: "GST number" });
    this.save = this.dialog.getByTestId("gst-number-save");
    this.cancel = this.dialog.getByRole("button", { name: "Cancel" });
    this.close = this.dialog.getByRole("button", { name: "Close" });
  }

  async goto(): Promise<void> {
    await this.page.goto(gstRegistrationPath);
    await expect(this.heading).toBeVisible();
    await this.waitUntilInteractive();
  }

  // Every button that opens a dialog is disabled in the server's HTML and marks itself as rendering that state until React
  // hydrates it, when its dialog can open.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.page.getByTestId("gst-registration-loading")).toHaveCount(0);
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  // A toast shows before the page a save refreshes has arrived, so a test that changes the registration through the API next, or
  // leaves the page, waits for the whole answer of the save.
  async saved(save: () => Promise<void>): Promise<void> {
    const answered = this.page.waitForEvent("requestfinished", isRegistrationSave);
    await save();
    await answered;
  }
}
