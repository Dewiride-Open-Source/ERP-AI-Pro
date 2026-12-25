import { expect, type Locator, type Page, type Request } from "@playwright/test";

import { editClientPath, newClientPath } from "./clients.page";

export type KindChoice =
  | "Business in India with a GST number"
  | "Client in India without a GST number"
  | "SEZ unit or developer"
  | "Client outside India";

// A Server Function call is a POST to the page that renders the form.
export function isSaveRequest(request: Request, pathname: string): boolean {
  return (
    request.method() === "POST" &&
    new URL(request.url()).pathname === pathname &&
    request.headers()["next-action"] !== undefined
  );
}

export class ClientForm {
  readonly heading: Locator;
  readonly form: Locator;
  readonly summary: Locator;
  readonly kind: Locator;
  readonly gstin: Locator;
  readonly legalName: Locator;
  readonly tradeName: Locator;
  readonly addressLine1: Locator;
  readonly addressLine2: Locator;
  readonly city: Locator;
  readonly state: Locator;
  readonly pinCode: Locator;
  readonly postalCode: Locator;
  readonly country: Locator;
  readonly email: Locator;
  readonly phone: Locator;
  readonly currency: Locator;
  readonly paymentDays: Locator;
  readonly tan: Locator;
  readonly cancel: Locator;

  constructor(
    protected readonly page: Page,
    formTestId: string,
    readonly save: Locator,
  ) {
    this.heading = page.getByRole("main").getByRole("heading", { level: 1 });
    this.form = page.getByTestId(formTestId);
    this.summary = this.form.locator("[data-slot='alert']");
    this.kind = this.form.getByTestId("client-kind");
    this.gstin = this.box("GST number (GSTIN)");
    this.legalName = this.box("Legal name");
    this.tradeName = this.box("Trade name");
    this.addressLine1 = this.box("Address line 1");
    this.addressLine2 = this.box("Address line 2");
    this.city = this.box("City");
    this.state = this.picker("State");
    this.pinCode = this.box("PIN code");
    this.postalCode = this.box("Postal code");
    this.country = this.picker("Country");
    this.email = this.box("Email for invoices");
    this.phone = this.box("Phone");
    this.currency = this.picker("Currency");
    this.paymentDays = this.box("Payment due (days)");
    this.tan = this.box("TAN");
    this.cancel = this.form.getByRole("link", { name: "Cancel", exact: true });
  }

  fieldOf(control: Locator): Locator {
    return control.locator("xpath=ancestor::*[@data-slot='field'][1]");
  }

  kindChoice(kind: KindChoice): Locator {
    return this.kind.getByRole("radio", { name: kind, exact: true });
  }

  // The labels of the boxes and pickers the form shows, in the order a person meets them, each saying whether it is required.
  async fields(): Promise<string[]> {
    return this.form
      .locator("label[data-slot='field-label']")
      .filter({ hasNot: this.page.getByRole("radio") })
      .evaluateAll((labels) =>
        labels.map((label) => [...label.childNodes].map((part) => part.textContent?.trim()).join(" ")),
      );
  }

  // A code typed in full puts its entry first, so one press of the arrow key reaches the option to choose.
  async choose(picker: Locator, code: string, option: string): Promise<void> {
    await picker.fill(code);
    const list = this.page.getByRole("listbox");
    const choice = list.getByRole("option", { name: option });
    await expect(choice).toBeVisible();
    await picker.press("ArrowDown");
    await expect(choice).toHaveAttribute("aria-selected", "true");
    await picker.press("Enter");
    await expect(list).toBeHidden();
    await expect(picker).toHaveValue(option);
  }

  private box(name: string): Locator {
    return this.form.getByRole("textbox", { name, exact: true });
  }

  private picker(name: string): Locator {
    return this.form.getByRole("combobox", { name, exact: true });
  }
}

export class NewClientPage extends ClientForm {
  constructor(page: Page) {
    super(page, "new-client-form", page.getByTestId("new-client-save"));
  }

  async goto(): Promise<void> {
    await this.page.goto(newClientPath);
    await expect(this.heading).toHaveText("Add a client");
    await expect(this.save).toBeEnabled();
  }
}

export class EditClientPage extends ClientForm {
  readonly unavailable: Locator;

  constructor(page: Page) {
    super(page, "edit-client-form", page.getByTestId("edit-client-save"));
    this.unavailable = page.getByTestId("edit-client-unavailable");
  }

  async goto(id: string): Promise<void> {
    await this.page.goto(editClientPath(id));
    await expect(this.heading).toBeVisible();
    await expect(this.save).toBeEnabled();
  }
}
