import {
  addClient,
  findClients,
  registeredClient,
  removeClients,
  uniqueGstin,
} from "../../../../fixtures/records/client-records";
import { assignRoles, uniquePrefix } from "../../../../fixtures/records/person-records";
import { expect, test, themes } from "../../../../fixtures/test";
import { ClientsPage } from "../../../../pages/clients/core/clients.page";
import {
  clientsCsv,
  ImportClientsPage,
  type ClientLine,
} from "../../../../pages/clients/core/import-clients.page";

const notAllowed = "You do not have permission to do this.";

function pune(legalName: string, gstin: string): ClientLine {
  return {
    "Kind of client": "Registered",
    "GST number": gstin,
    "Legal name": legalName,
    "Address line 1": "12 Station Road",
    City: "Pune",
    "PIN or postal code": "411005",
  };
}

test.describe("adding clients from a file for a finance person", () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("opens the page from the list and adds the clients of a file", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const listPage = new ClientsPage(page);
        const importPage = new ImportClientsPage(page);
        const prefix = uniquePrefix("clients");
        await assignRoles(request, person, ["finance"]);
        try {
          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await capture("clients-finance");
          await listPage.importLink.click();
          await expect(importPage.heading).toBeVisible();
          await importPage.waitUntilInteractive();
          await importPage.choose(
            clientsCsv(
              "clients.csv",
              [pune(`${prefix} First`, uniqueGstin("27")), pune(`${prefix} Second`, uniqueGstin("27"))],
              ["Legal name", "Address line 1", "City", "PIN or postal code", "GST number", "Kind of client"],
            ),
          );
          await importPage.importButton.click();
          await expect(importPage.outcome).toContainText("Added 2 clients.");
          await capture("import-clients-finance");
          await importPage.outcomeLink.click();
          await expect(listPage.heading).toBeVisible();
          expect(await findClients(api, prefix), "the clients of the file").toHaveLength(2);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("is refused the check and the addition by a page loaded before the role was taken away", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const importPage = new ImportClientsPage(page);
    const prefix = uniquePrefix("clients");
    const [taken, fresh] = [uniqueGstin("27"), uniqueGstin("27")];
    await assignRoles(request, person, ["finance"]);
    try {
      const known = await addClient(api, registeredClient(`${prefix} Known`, { gstin: taken }));
      const file = clientsCsv("clients.csv", [
        pune(`${prefix} Known`, taken),
        pune(`${prefix} Never added`, fresh),
      ]);
      await importPage.goto();
      await importPage.choose(file);
      await expect(importPage.importButton).toHaveText("Add 1 client");
      await assignRoles(request, person, ["manager"]);

      await importPage.importButton.click();
      await expect(importPage.summary).toContainText(notAllowed);
      await importPage.choose(file);
      await expect(importPage.refusal).toHaveText(`clients.csv could not be checked. ${notAllowed}`);
      await expect(importPage.file).toHaveCount(0);
      await assignRoles(request, person, ["finance"]);
      expect(await findClients(api, prefix), "the clients after both refusals").toEqual([known]);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });
});
