import { expect, type Locator, type Page } from "@playwright/test";

import { ChosenFilesBox } from "../../platform/attachments/chosen-files.page";

import { clientPath } from "./clients.page";
import { engagementPath } from "./engagement.page";

export type BillingChoice = "Time worked" | "A fixed price" | "An amount a month" | "Milestones";

export type RateRow = {
  readonly designation: Locator;
  readonly rate: Locator;
  readonly per: Locator;
  readonly from: Locator;
  readonly remove: Locator;
};

export type MilestoneRow = {
  readonly name: Locator;
  readonly amount: Locator;
  readonly expectedOn: Locator;
  readonly remove: Locator;
};

export function newEngagementPath(clientId: string): string {
  return `${clientPath(clientId)}/engagements/new`;
}

export function editEngagementPath(clientId: string, engagementId: string): string {
  return `${engagementPath(clientId, engagementId)}/edit`;
}

export class EngagementForm {
  readonly heading: Locator;
  readonly form: Locator;
  readonly summary: Locator;
  readonly name: Locator;
  readonly startsOn: Locator;
  readonly endsOn: Locator;
  readonly billing: Locator;
  readonly price: Locator;
  readonly amountAMonth: Locator;
  readonly rates: Locator;
  readonly addRate: Locator;
  readonly milestones: Locator;
  readonly addMilestone: Locator;
  readonly orderNumber: Locator;
  readonly orderDate: Locator;
  readonly responsible: Locator;
  readonly reminderDays: Locator;
  readonly cancel: Locator;
  readonly calendar: Locator;
  readonly unavailable: Locator;

  constructor(
    protected readonly page: Page,
    formTestId: string,
    readonly save: Locator,
  ) {
    this.heading = page.getByRole("main").getByRole("heading", { level: 1 });
    this.form = page.getByTestId(formTestId);
    this.summary = this.form.locator("[data-slot='alert']");
    this.name = this.box("Name");
    this.startsOn = this.box("Starts on");
    this.endsOn = this.box("Ends on");
    this.billing = this.form.getByTestId("engagement-billing");
    this.price = this.box("Price");
    this.amountAMonth = this.box("Amount a month");
    this.rates = this.form.getByTestId("engagement-rate");
    this.addRate = this.form.getByRole("button", { name: "Add a rate", exact: true });
    this.milestones = this.form.getByTestId("engagement-milestone");
    this.addMilestone = this.form.getByRole("button", { name: "Add a milestone", exact: true });
    this.orderNumber = this.box("Client's order number");
    this.orderDate = this.box("Date of the order");
    this.responsible = this.form.getByRole("combobox", { name: "Person responsible", exact: true });
    this.reminderDays = this.box("Remind before the end (days)");
    this.cancel = this.form.getByRole("link", { name: "Cancel", exact: true });
    this.calendar = page.getByRole("dialog", { name: "Choose date", exact: true });
    this.unavailable = page.getByTestId("engagement-unavailable");
  }

  billingChoice(billing: BillingChoice): Locator {
    return this.billing.getByRole("radio", { name: billing, exact: true });
  }

  rate(number: number): RateRow {
    const group = this.form.getByRole("group", { name: `Rate ${number}`, exact: true });
    return {
      designation: group.getByRole("combobox", { name: "Designation", exact: true }),
      rate: group.getByRole("textbox", { name: "Rate", exact: true }),
      per: group.getByRole("combobox", { name: "Per", exact: true }),
      from: group.getByRole("textbox", { name: "From", exact: true }),
      remove: group.getByRole("button", { name: `Remove rate ${number}`, exact: true }),
    };
  }

  milestone(number: number): MilestoneRow {
    const group = this.form.getByRole("group", { name: `Milestone ${number}`, exact: true });
    return {
      name: group.getByRole("textbox", { name: "Milestone", exact: true }),
      amount: group.getByRole("textbox", { name: "Amount", exact: true }),
      expectedOn: group.getByRole("textbox", { name: "Expected on", exact: true }),
      remove: group.getByRole("button", { name: `Remove milestone ${number}`, exact: true }),
    };
  }

  fieldOf(control: Locator): Locator {
    return control.locator("xpath=ancestor::*[@data-slot='field'][1]");
  }

  calendarButton(date: Locator): Locator {
    return this.fieldOf(date).getByRole("button", { name: "Choose date", exact: true });
  }

  // The search text is unique to the test, so the list it leaves holds the one option to choose, whose name may also hold a
  // description, such as a person's designation.
  async choose(picker: Locator, search: string): Promise<void> {
    await picker.fill(search);
    const list = this.page.getByRole("listbox");
    const option = list.getByRole("option");
    await expect(option).toHaveCount(1);
    await expect(option).toContainText(search);
    await picker.press("ArrowDown");
    await expect(option).toHaveAttribute("aria-selected", "true");
    await picker.press("Enter");
    await expect(list).toBeHidden();
    await expect(picker).toHaveValue(search);
  }

  // Mobile Safari gives the focus back to a list's button only once the list has faded out.
  async choosePer(rate: RateRow, unit: "Hour" | "Day"): Promise<void> {
    await rate.per.click();
    const option = this.page.getByRole("option", { name: unit, exact: true });
    await option.click();
    await expect(option).toBeHidden();
    await expect(rate.per).toBeFocused();
    await expect(rate.per).toHaveText(unit);
  }

  private box(name: string): Locator {
    return this.form.getByRole("textbox", { name, exact: true });
  }
}

export class NewEngagementPage extends EngagementForm {
  readonly files: ChosenFilesBox;

  constructor(page: Page) {
    super(page, "new-engagement-form", page.getByTestId("new-engagement-save"));
    this.files = new ChosenFilesBox(this.form);
  }

  async goto(clientId: string): Promise<void> {
    await this.page.goto(newEngagementPath(clientId));
    await expect(this.heading).toBeVisible();
    await expect(this.save).toBeEnabled();
  }
}

export class EditEngagementPage extends EngagementForm {
  constructor(page: Page) {
    super(page, "edit-engagement-form", page.getByTestId("edit-engagement-save"));
  }

  async goto(clientId: string, engagementId: string): Promise<void> {
    await this.page.goto(editEngagementPath(clientId, engagementId));
    await expect(this.heading).toBeVisible();
    await expect(this.save).toBeEnabled();
  }
}
