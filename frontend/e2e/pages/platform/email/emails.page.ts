import { expect, type Locator, type Page } from "@playwright/test";

import { DataTableRegion } from "../../shared/lists/data-table.page";

export const emailsPath = "/platform/email";

const indiaDateTime = new Intl.DateTimeFormat("en-IN", {
  timeZone: "Asia/Kolkata",
  dateStyle: "medium",
  timeStyle: "short",
});

export function testEmailToast(address: string): string {
  return `A test email to ${address} is waiting to leave. The list below shows what becomes of it.`;
}

export function istDateTime(instant: string | null): string {
  expect(instant, "a time the API answers").not.toBeNull();
  return indiaDateTime.format(new Date(instant ?? ""));
}

export class EmailsPage {
  readonly heading: Locator;
  readonly deliveryCard: Locator;
  readonly deliveryUnavailable: Locator;
  readonly sendTest: Locator;
  readonly sendTestError: Locator;
  readonly emailsCard: Locator;
  readonly emailsHeading: Locator;
  readonly emailsUnavailable: Locator;
  readonly news: Locator;
  readonly list: DataTableRegion;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole("heading", { name: "Emails", exact: true, level: 1 });
    this.deliveryCard = page.getByTestId("email-delivery-card");
    this.deliveryUnavailable = page.getByTestId("email-delivery-unavailable");
    this.sendTest = this.deliveryCard.getByTestId("email-send-test");
    this.sendTestError = this.deliveryCard.getByTestId("email-send-test-error");
    this.emailsCard = page.getByTestId("emails-card");
    this.emailsHeading = this.emailsCard.getByRole("heading", { name: "All emails", level: 2 });
    this.emailsUnavailable = page.getByTestId("emails-unavailable");
    this.news = this.emailsCard.getByTestId("emails-news");
    this.list = new DataTableRegion(page, this.emailsCard);
  }

  async goto(query = ""): Promise<void> {
    await this.page.goto(`${emailsPath}${query}`);
    await expect(this.heading).toBeVisible();
  }

  // The buttons that send, like the list's controls, are disabled in the server's HTML and mark themselves as rendering that
  // state until React hydrates them.
  async waitUntilInteractive(): Promise<void> {
    await this.list.waitUntilInteractive();
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  // A test gives each of its emails a subject of its own, so a row is found by its subject whether the list shows a table or, on
  // a narrow screen, cards.
  async email(subject: string): Promise<Locator> {
    return (await this.list.rows()).filter({
      has: this.page.getByTestId("email-subject").and(this.page.getByText(subject, { exact: true })),
    });
  }

  async subjects(): Promise<string[]> {
    return (await this.list.rows()).getByTestId("email-subject").allInnerTexts();
  }

  subject(email: Locator): Locator {
    return email.getByTestId("email-subject");
  }

  state(email: Locator): Locator {
    return email.getByTestId("email-state");
  }

  sendAgain(email: Locator): Locator {
    return email.getByTestId("email-send-again");
  }

  sendAgainError(email: Locator): Locator {
    return email.getByTestId("email-send-again-error");
  }

  // How many pixels the list needs beyond its room: its widest card, or its table, which scrolls sideways when it does not fit
  // and then hides the buttons at the end of its rows.
  async overflow(): Promise<number> {
    if (await this.list.showsCards()) {
      return this.list.cardList.evaluate((cards) => {
        const width = cards.getBoundingClientRect().width;
        return Math.max(
          ...[...cards.querySelectorAll("[data-testid='data-table-card']")].map(
            (card) => card.getBoundingClientRect().width - width,
          ),
        );
      });
    }
    return this.list.table
      .locator("xpath=..")
      .evaluate((container) => container.scrollWidth - container.clientWidth);
  }
}
