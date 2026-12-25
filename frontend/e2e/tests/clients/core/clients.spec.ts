import { randomUUID } from "node:crypto";

import { withholdClientBundles } from "../../../fixtures/client-bundles";
import { expectMissingPage } from "../../../fixtures/navigation";
import {
  addClient,
  clientApi,
  overseasClient,
  registeredClient,
  removeClients,
  setClientStatus,
  uniqueGstin,
} from "../../../fixtures/records/client-records";
import { uniquePrefix } from "../../../fixtures/records/person-records";
import { expect, test, themes } from "../../../fixtures/test";
import { EditClientPage, NewClientPage } from "../../../pages/clients/core/client-form.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import {
  clientPath,
  clientsPath,
  ClientsPage,
  editClientPath,
  newClientPath,
} from "../../../pages/clients/core/clients.page";

test.describe("clients", () => {
  test.use({ persona: "administrator" });

  test.describe("before the pages are interactive", () => {
    test("keep the list, the forms and the client's actions inert so no click is lost", async ({
      page,
      api,
    }) => {
      const prefix = uniquePrefix("clients");
      const listPage = new ClientsPage(page);
      const clientPage = new ClientPage(page);
      const newPage = new NewClientPage(page);
      const editPage = new EditClientPage(page);
      try {
        const { id } = await addClient(api, registeredClient(`${prefix} Waiting`));
        await withholdClientBundles(page);

        await listPage.goto();
        await expect(listPage.list.root).toHaveAttribute("data-hydrating", "");

        await page.goto(clientPath(id));
        await expect(clientPage.statusAction).toBeDisabled();
        await expect(clientPage.deleteAction).toBeDisabled();

        for (const [path, form] of [
          [newClientPath, newPage],
          [editClientPath(id), editPage],
        ] as const) {
          await page.goto(path);
          await expect(form.save, path).toBeDisabled();
          await expect(form.save, path).toHaveAttribute("data-hydrating", "");
        }
      } finally {
        await removeClients(api, prefix);
      }
    });
  });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("lists every kind of client, searches by name or GST number, filters, sorts and hides columns", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const listPage = new ClientsPage(page);
        const clientPage = new ClientPage(page);
        const { list } = listPage;
        const prefix = uniquePrefix("clients");
        const gstin = uniqueGstin("29");
        const names = {
          abroad: `${prefix} Abroad`,
          business: `${prefix} Business`,
          person: `${prefix} Person`,
          zone: `${prefix} Zone`,
        };
        try {
          const business = await addClient(
            api,
            registeredClient(names.business, { gstin, tradeName: "Residency Works" }),
          );
          await addClient(api, overseasClient(names.abroad));
          await addClient(api, {
            kind: "unregistered",
            legalName: names.person,
            addressLine1: "7 Marine Drive",
            city: "Mumbai",
            stateCode: "27",
            postalCode: "400020",
            paymentDays: 0,
          });
          const zone = await addClient(
            api,
            registeredClient(names.zone, {
              kind: "specialEconomicZone",
              gstin: uniqueGstin("33"),
              paymentDays: 1,
            }),
          );
          await setClientStatus(api, zone, "inactive");

          await listPage.goto();
          await listPage.waitUntilInteractive();
          await expect(page).toHaveTitle("Clients · ERP-AI-Pro");
          await expect(listPage.unavailable).toHaveCount(0);
          await expect(listPage.addLink).toHaveAttribute("href", newClientPath);
          await expect(list.filters).toMatchAriaSnapshot(`
            - search "Filter clients":
              - group:
                - text: Name or GST number
                - group:
                  - group
                  - searchbox "Name or GST number"
              - group:
                - text: Kind
                - button "Kind Any"
              - group:
                - text: Status
                - button "Status Any"
              - button "Apply filters"
          `);

          const search = list.textFilter("Name or GST number");
          await search.fill(prefix);
          await list.applyFilters.click();
          await expect(page).toHaveURL(
            (url) => url.pathname === clientsPath && url.search === `?search=${prefix}`,
          );
          await expect(list.status).toHaveText("Showing all 4 clients. Sorted by Name, A to Z.");
          await expect
            .poll(() => listPage.names())
            .toEqual([names.abroad, names.business, names.person, names.zone]);
          await capture("clients");

          const cards = await list.showsCards();
          const shown = [
            {
              name: names.abroad,
              details: ["Outside India", "—", "United States of America", "45 days", "Active"],
            },
            {
              name: names.business,
              details: ["In India, with a GST number", gstin, "Karnataka", "30 days", "Active"],
            },
            {
              name: names.person,
              details: ["In India, no GST number", "—", "Maharashtra", "On the invoice date", "Active"],
            },
            {
              name: names.zone,
              details: ["SEZ unit or developer", zone.gstin ?? "", "Tamil Nadu", "1 day", "Inactive"],
            },
          ];
          for (const { name, details } of shown) {
            await expect(listPage.row(name).getByRole(cards ? "definition" : "cell"), name).toHaveText(
              details,
            );
          }
          await expect(listPage.row(names.business)).toContainText("Residency Works");
          if (cards) {
            await expect(listPage.row(names.business).getByRole("term")).toHaveText([
              "Kind",
              "GST number",
              "State or country",
              "Payment due",
              "Status",
            ]);
          } else {
            await expect(list.columnHeader("Name")).toHaveAttribute("aria-sort", "ascending");
          }

          await list.sortBy("Payment due", "Payment due, highest first");
          await expect(page).toHaveURL((url) => url.searchParams.get("sort") === "paymentDays:desc");
          await expect(list.status).toHaveText(
            "Showing all 4 clients. Sorted by Payment due, highest first.",
          );
          await expect
            .poll(() => listPage.names())
            .toEqual([names.abroad, names.business, names.zone, names.person]);

          await list.chooseOptions("Kind", ["In India, with a GST number", "SEZ unit or developer"]);
          await list.applyFilters.click();
          await expect(page).toHaveURL(
            (url) => url.searchParams.getAll("kind").join() === "registered,specialEconomicZone",
          );
          await expect(list.optionsFilter("Kind")).toHaveAccessibleName("Kind 2 selected");
          await expect.poll(() => listPage.names()).toEqual([names.business, names.zone]);

          await list.chooseOptions("Status", ["Inactive"]);
          await list.applyFilters.click();
          await expect(page).toHaveURL((url) => url.searchParams.get("status") === "inactive");
          await expect(list.status).toHaveText("Showing 1 client.");
          await expect.poll(() => listPage.names()).toEqual([names.zone]);
          await capture("clients-filtered", listPage.listCard);

          await listPage.goto(`?search=${gstin.toLowerCase()}`);
          await listPage.waitUntilInteractive();
          await expect
            .poll(() => listPage.names(), "the client with that GST number")
            .toEqual([names.business]);

          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await list.choosePageSize(10);
          await expect(page).toHaveURL((url) => url.searchParams.get("size") === "10");
          await list.setColumnVisible("GST number", false);
          await expect(page).toHaveURL((url) => url.searchParams.get("hide") === "gstin");
          await expect(listPage.row(names.business)).not.toContainText(gstin);
          await list.setColumnVisible("GST number", true);
          await expect(page).toHaveURL((url) => !url.searchParams.has("hide"));
          await expect(listPage.row(names.business)).toContainText(gstin);

          await listPage.goto(`?search=${prefix}-nobody`);
          await listPage.waitUntilInteractive();
          await expect(list.noMatches).toContainText("No clients match these filters.");
          await expect(list.status).toHaveText("No clients to show.");
          await capture("clients-no-matches", listPage.listCard);
          await list.noMatches.getByRole("link", { name: "Clear filters" }).click();
          await expect(page).toHaveURL((url) => url.pathname === clientsPath && url.search === "");

          await listPage.goto(`?search=${prefix}`);
          await listPage.nameLink(names.business).click();
          await expect(page).toHaveURL((url) => url.pathname === clientPath(business.id));
          await expect(clientPage.heading).toHaveText(names.business);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("sorts by every column that has an order, both ways, and turns the pages of a long list", async ({
    page,
    api,
  }) => {
    test.slow();
    const listPage = new ClientsPage(page);
    const { list } = listPage;
    const prefix = uniquePrefix("clients");
    const view = `?search=${prefix}&size=10`;
    const inactive = 5;
    const numbers = Array.from({ length: 11 }, (_, index) => index + 1);
    const nameOf = (number: number) => `${prefix} ${String(number).padStart(2, "0")}`;
    const paymentDaysOf = (number: number) => (number * 4) % 11;
    const stateCodeOf = (number: number) => String(((number * 7) % 11) + 1).padStart(2, "0");
    const byPaymentDays = numbers.toSorted((a, b) => paymentDaysOf(a) - paymentDaysOf(b));
    const byGstin = numbers.toSorted((a, b) => Number(stateCodeOf(a)) - Number(stateCodeOf(b)));
    const expectAddress = (search: string) =>
      expect(page).toHaveURL((url) => url.pathname === clientsPath && url.search === search);
    const expectSortedBy = async (choice: string, sort: string | null) => {
      await expect(page).toHaveURL((url) => url.searchParams.get("sort") === sort);
      await expect(list.status).toHaveText(`Showing 1–10 of 11 clients. Sorted by ${choice}.`);
    };
    try {
      for (const number of numbers) {
        const added = await addClient(
          api,
          registeredClient(nameOf(number), {
            gstin: uniqueGstin(stateCodeOf(number)),
            paymentDays: paymentDaysOf(number),
          }),
        );
        if (number === inactive) await setClientStatus(api, added, "inactive");
      }

      await listPage.goto(view);
      await listPage.waitUntilInteractive();
      for (const { header, choice, sort, order } of [
        { header: "GST number", choice: "GST number, A to Z", sort: "gstin:asc", order: byGstin },
        {
          header: "GST number",
          choice: "GST number, Z to A",
          sort: "gstin:desc",
          order: byGstin.toReversed(),
        },
        {
          header: "Payment due",
          choice: "Payment due, highest first",
          sort: "paymentDays:desc",
          order: byPaymentDays.toReversed(),
        },
        {
          header: "Payment due",
          choice: "Payment due, lowest first",
          sort: "paymentDays:asc",
          order: byPaymentDays,
        },
        { header: "Name", choice: "Name, A to Z", sort: null, order: numbers },
        { header: "Name", choice: "Name, Z to A", sort: "legalName:desc", order: numbers.toReversed() },
      ]) {
        await list.sortBy(header, choice);
        await expectSortedBy(choice, sort);
        await expect.poll(() => listPage.names(), choice).toEqual(order.slice(0, 10).map(nameOf));
      }
      await list.sortBy("Status", "Status, A to Z");
      await expectSortedBy("Status, A to Z", "status:asc");
      expect(await listPage.names(), "the active clients first").not.toContain(nameOf(inactive));
      await list.sortBy("Status", "Status, Z to A");
      await expectSortedBy("Status, Z to A", "status:desc");
      expect((await listPage.names())[0], "the inactive client first").toBe(nameOf(inactive));

      await listPage.goto(view);
      await listPage.waitUntilInteractive();
      await expect(list.pageLabel).toHaveText("Page 1 of 2");
      await list.nextPage.click();
      await expectAddress(`${view}&page=2`);
      await expect(list.pageLabel).toHaveText("Page 2 of 2");
      await expect(list.status).toHaveText("Showing 11–11 of 11 clients. Sorted by Name, A to Z.");
      await expect.poll(() => listPage.names()).toEqual([nameOf(11)]);
      await list.previousPage.click();
      await expectAddress(view);
      await list.lastPage.click();
      await expectAddress(`${view}&page=2`);
      await list.firstPage.click();
      await expectAddress(view);

      await listPage.goto(`${view}&page=99`);
      await expectAddress(`${view}&page=2`);
      await expect(list.pageLabel).toHaveText("Page 2 of 2");
    } finally {
      await removeClients(api, prefix);
    }
  });

  test.describe("that does not exist", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 404/ });

    test("answers the not-found page, and the API its own problem", async ({ page, api }) => {
      for (const id of [randomUUID(), "not-a-client"]) {
        await expectMissingPage(page, clientPath(id));
        await expectMissingPage(page, editClientPath(id));
      }

      const missing = clientApi(randomUUID());
      const answer = await api.get(missing);
      expect(answer.status()).toBe(404);
      expect(await answer.json()).toMatchObject({ code: "client.not-found", instance: missing });
    });
  });
});
