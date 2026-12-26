import type { Locator, Page } from "@playwright/test";

import { SearchedListRegion } from "../../shared/lists/searched-list.page";

// The contracts with a client, a card of the client's page.
export class ClientEngagements {
  readonly card: Locator;
  readonly heading: Locator;
  readonly addLink: Locator;
  readonly empty: Locator;
  readonly list: SearchedListRegion;

  constructor(page: Page) {
    this.card = page.getByTestId("client-engagements");
    this.heading = this.card.getByRole("heading", { name: "Contracts", level: 2 });
    this.addLink = page.getByTestId("engagements-add");
    this.empty = page.getByTestId("engagements-empty");
    this.list = new SearchedListRegion(this.card, {
      label: "Contracts",
      searchLabel: "Contract or person responsible",
      titleHeading: "Contract",
    });
  }

  nameLink(name: string): Locator {
    return this.list.row(name).getByRole("link", { name, exact: true });
  }
}
