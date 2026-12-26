import { dayInIndia } from "../../../fixtures/dates";
import { addClient, registeredClient, removeClients } from "../../../fixtures/records/client-records";
import {
  addEngagement,
  type EngagementToAdd,
  fixedPriceContract,
  ownRecordId,
} from "../../../fixtures/records/engagement-records";
import {
  createDesignationRecord,
  registerPersonRecord,
  removeRecords,
  uniquePrefix,
} from "../../../fixtures/records/person-records";
import { expect, tabOntoLink, test, themes } from "../../../fixtures/test";
import { ClientEngagements } from "../../../pages/clients/core/client-engagements.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import { newEngagementPath } from "../../../pages/clients/core/engagement-form.page";
import { EngagementPage, engagementPath } from "../../../pages/clients/core/engagement.page";
import { typedDate } from "../../../pages/identity/users/person.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

test.describe("the contracts with a client, on the client's page", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("lists running contracts first, then what has not started and what has ended, and finds it by its name or person", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const clientPage = new ClientPage(page);
        const contracts = new ClientEngagements(page);
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const [developer, asha] = [`${prefix} Developer`, `${prefix} Asha`];
        const [auditFrom, auditTo, careFrom] = [dayInIndia(-200), dayInIndia(-100), dayInIndia(-60)];
        const [rebuildFrom, rebuildTo] = [dayInIndia(-10), dayInIndia(80)];
        const [appFrom, designDay, appTo] = [dayInIndia(15), dayInIndia(45), dayInIndia(150)];
        const designations: string[] = [];
        const people: string[] = [];
        try {
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
          const without = await addClient(api, registeredClient(`${prefix} Without contracts`));
          const designation = await createDesignationRecord(api, developer);
          designations.push(designation.id);
          const other = await registerPersonRecord(api, {
            displayName: asha,
            workEmail: `${prefix}@example.com`,
            dateOfJoining: dayInIndia(-400),
          });
          people.push(other.id);
          const own = await ownRecordId(api);
          const agreed: readonly EngagementToAdd[] = [
            {
              name: "Yearly audit",
              startsOn: auditFrom,
              endsOn: auditTo,
              billing: "timeWorked",
              rates: [
                { designationId: designation.id, unit: "day", amount: 12_000, effectiveFrom: auditFrom },
              ],
              responsibleId: own,
            },
            {
              name: "Mobile app",
              startsOn: appFrom,
              endsOn: appTo,
              billing: "milestones",
              milestones: [
                { name: "Design", amount: 100_000.1, expectedOn: designDay },
                { name: "Release", amount: 200_000.2, expectedOn: appTo },
              ],
              responsibleId: other.id,
            },
            {
              name: "Website care",
              startsOn: careFrom,
              billing: "monthly",
              amount: 75_000,
              responsibleId: own,
            },
            fixedPriceContract("Website rebuild", own, { startsOn: rebuildFrom, endsOn: rebuildTo }),
          ];
          for (const engagement of agreed) await addEngagement(api, client.id, engagement);

          await clientPage.goto(client.id);
          await expect(contracts.heading).toBeVisible();
          const [mine, theirs] = [person?.name ?? "", asha];
          const between = (first: string, last: string) => `${typedDate(first)} to ${typedDate(last)}`;
          expect(await contracts.list.rows()).toEqual([
            {
              Contract: "Website rebuild",
              State: "Running",
              "Billed by": "A fixed price",
              Amount: "₹1,50,000.00",
              Dates: between(rebuildFrom, rebuildTo),
              "Person responsible": mine,
            },
            {
              Contract: "Website care",
              State: "Running",
              "Billed by": "An amount a month",
              Amount: "₹75,000.00 a month",
              Dates: `From ${typedDate(careFrom)}`,
              "Person responsible": mine,
            },
            {
              Contract: "Mobile app",
              State: "Not started",
              "Billed by": "Milestones",
              Amount: "₹3,00,000.30 in all",
              Dates: between(appFrom, appTo),
              "Person responsible": theirs,
            },
            {
              Contract: "Yearly audit",
              State: "Ended",
              "Billed by": "Time worked",
              Amount: "By its rates",
              Dates: between(auditFrom, auditTo),
              "Person responsible": mine,
            },
          ]);
          await expect(contracts.list.status).toHaveText("Showing all 4 contracts.");
          await expect(contracts.addLink).toHaveAccessibleName("Add a contract");
          await expect(contracts.addLink).toHaveAttribute("href", newEngagementPath(client.id));
          await capture("client-engagements");

          await contracts.list.searchFor("website");
          await expect(contracts.list.status).toHaveText("Showing all 2 contracts.");
          expect(await contracts.list.titles()).toEqual(["Website rebuild", "Website care"]);
          await contracts.list.searchFor(asha);
          await expect(contracts.list.status).toHaveText("Showing 1 contract.");
          expect(await contracts.list.titles()).toEqual(["Mobile app"]);
          await contracts.list.searchFor("no such contract");
          await expect(contracts.list.noMatches).toContainText("No contracts match this search.");
          await expect(contracts.list.noMatches).toContainText(
            "Search by other words from the name of the contract or of the person responsible.",
          );
          await capture("client-engagements-no-matches", contracts.card);
          await contracts.list.clearSearch.click();
          await expect(contracts.list.status).toHaveText("Showing all 4 contracts.");

          await contracts.nameLink("Mobile app").click();
          await expect(page).toHaveURL((url) =>
            url.pathname.startsWith(`${clientPath(client.id)}/engagements/`),
          );
          await expect(contractPage.heading).toHaveText("Mobile app");
          await expect(contractPage.detail("Person responsible")).toHaveText(asha);
          await contractPage.client.click();
          await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
          await expect(clientPage.heading).toHaveText(`${prefix} Private Limited`);
          await new AppShell(page).waitUntilLoaded();

          await clientPage.goto(without.id);
          await expect(contracts.empty).toMatchAriaSnapshot(`
            - text: No contracts are recorded yet. Add the first one with Add a contract.
          `);
          await expect(contracts.list.search).toHaveCount(0);
          await capture("client-engagements-none", contracts.card);
        } finally {
          await removeClients(api, prefix);
          await removeRecords(api, { people, designations });
        }
      });
    });
  }

  test("shows ten contracts a page, and keeps the page and the search in the address", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const contracts = new ClientEngagements(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const own = await ownRecordId(api);
      const names = Array.from({ length: 11 }, (_, index) => `Release ${String(index + 1).padStart(2, "0")}`);
      const ids: string[] = [];
      for (const [index, name] of names.entries()) {
        const added = await addEngagement(
          api,
          client.id,
          fixedPriceContract(name, own, { startsOn: dayInIndia(-index) }),
        );
        ids.push(added.id);
      }

      await clientPage.goto(client.id);
      await expect(contracts.list.status).toHaveText("Showing 1–10 of 11 contracts.");
      expect(await contracts.list.titles()).toEqual(names.slice(0, 10));
      await expect(contracts.list.pageLabel).toHaveText("Page 1 of 2");
      await tabOntoLink(page, contracts.list.pageLink("Next page"));
      await page.keyboard.press("Enter");
      await expect(contracts.list.pageLabel).toHaveText("Page 2 of 2");
      await expect(page).toHaveURL((url) => url.searchParams.get("page") === "2");
      expect(await contracts.list.titles()).toEqual(names.slice(10));

      await contracts.nameLink("Release 11").click();
      await expect(page).toHaveURL((url) => url.pathname === engagementPath(client.id, ids[10] ?? ""));
      await expect(contractPage.heading).toHaveText("Release 11");
      await page.goBack();
      await expect(contracts.list.pageLabel, "the page of the list the person came from").toHaveText(
        "Page 2 of 2",
      );

      await contracts.list.searchFor("release 1");
      await expect(contracts.list.status).toHaveText("Showing all 3 contracts.");
      await expect(page).toHaveURL((url) => url.searchParams.get("q") === "release 1");
      await page.reload();
      await expect(contracts.list.searchBox).toHaveValue("release 1");
      expect(await contracts.list.titles()).toEqual(["Release 01", "Release 10", "Release 11"]);

      await tabOntoLink(page, contracts.list.clearSearch);
      await page.keyboard.press("Enter");
      await expect(contracts.list.status).toHaveText("Showing 1–10 of 11 contracts.");
      await expect(contracts.list.searchBox).toHaveValue("");

      await contracts.list.pageLink("Next page").click();
      await contracts.nameLink("Release 11").click();
      await expect(contractPage.heading).toHaveText("Release 11");
      await contractPage.waitUntilInteractive();
      await contractPage.deleteAction.click();
      await contractPage.answer("Delete Release 11?", "Delete");
      await expect(contracts.list.status).toHaveText("Showing all 10 contracts.");
      await page.goBack();
      await expect(page, "the second page is gone with the only contract on it").toHaveURL(
        (url) => url.pathname === clientPath(client.id) && url.search === "",
      );
      await expect(contracts.list.status).toHaveText("Showing all 10 contracts.");
      expect(await contracts.list.titles()).toEqual(names.slice(0, 10));
    } finally {
      await removeClients(api, prefix);
    }
  });
});
