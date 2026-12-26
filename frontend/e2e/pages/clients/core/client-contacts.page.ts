import type { Locator, Page } from "@playwright/test";

export type PurposeChoice = "Invoices and payments" | "The work itself" | "Signing agreements";

// The contact people of a client, a card of the client's page.
export class ClientContacts {
  readonly card: Locator;
  readonly heading: Locator;
  readonly names: Locator;
  readonly addButton: Locator;
  readonly empty: Locator;
  readonly dialog: Locator;
  readonly summary: Locator;
  readonly name: Locator;
  readonly jobTitle: Locator;
  readonly contactFor: Locator;
  readonly workEmail: Locator;
  readonly phoneNumber: Locator;
  readonly save: Locator;
  readonly cancel: Locator;
  readonly close: Locator;

  constructor(private readonly page: Page) {
    this.card = page.getByTestId("client-contacts");
    this.heading = this.card.getByRole("heading", { name: "Contact people", level: 2 });
    this.names = this.card.getByTestId("contact-name");
    this.addButton = page.getByTestId("contacts-add");
    this.empty = page.getByTestId("contacts-empty");
    this.dialog = page.getByRole("dialog").filter({ has: page.getByTestId("contact-form") });
    this.summary = this.dialog.locator("[data-slot='alert']");
    this.name = this.box("Name");
    this.jobTitle = this.box("Job title");
    this.contactFor = this.dialog.getByRole("group", { name: "Contact for" });
    this.workEmail = this.box("Work email");
    this.phoneNumber = this.box("Phone number");
    this.save = this.dialog.getByTestId("contact-save");
    this.cancel = this.dialog.getByRole("button", { name: "Cancel" });
    this.close = this.dialog.getByRole("button", { name: "Close" });
  }

  purpose(label: PurposeChoice): Locator {
    return this.contactFor.getByRole("checkbox", { name: label });
  }

  row(name: string): Locator {
    return this.card
      .getByTestId("contact")
      .filter({ has: this.page.getByTestId("contact-name").getByText(name, { exact: true }) });
  }

  change(name: string): Locator {
    return this.row(name).getByRole("button", { name: `Change ${name}`, exact: true });
  }

  delete(name: string): Locator {
    return this.row(name).getByRole("button", { name: `Delete ${name}`, exact: true });
  }

  refusal(name: string): Locator {
    return this.row(name).getByTestId("contact-delete-error");
  }

  private box(name: string): Locator {
    return this.dialog.getByRole("textbox", { name, exact: true });
  }
}
