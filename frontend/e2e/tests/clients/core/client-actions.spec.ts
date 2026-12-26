import {
  addClient,
  clientApi,
  readClient,
  registeredClient,
  removeClients,
  setClientStatus,
} from "../../../fixtures/records/client-records";
import { uniquePrefix } from "../../../fixtures/records/person-records";
import { expect, test, themes } from "../../../fixtures/test";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientsPath, ClientsPage } from "../../../pages/clients/core/clients.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

test.describe("a client's status and deletion", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("makes a client inactive and active again, and refuses a page that is out of date", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const prefix = uniquePrefix("clients");
        const name = `${prefix} Private Limited`;
        const makeInactive = `Make ${name} inactive?`;
        const makeActive = `Make ${name} active again?`;
        try {
          const { id } = await addClient(api, registeredClient(name));

          await clientPage.goto(id);
          await expect(clientPage.header).toMatchAriaSnapshot(`
            - paragraph: Clients
            - heading "${name}" [level=1]
            - paragraph: In India, with a GST number Active
            - link "Edit details"
            - button "Make inactive"
            - button "Delete"
          `);

          await clientPage.statusAction.click();
          await expect(clientPage.confirmation(makeInactive)).toMatchAriaSnapshot(`
            - alertdialog "${makeInactive}":
              - heading "${makeInactive}" [level=2]
              - paragraph: Do this when the company does no more work for this client. It stays in the list with its details, and you can make it active again.
              - button "Keep it active"
              - button "Make inactive"
          `);
          await capture("client-make-inactive", clientPage.confirmation(makeInactive));
          await clientPage.answer(makeInactive, "Keep it active");
          await expect(clientPage.statusAction).toBeFocused();
          expect((await readClient(api, id)).status, "the status kept").toBe("active");

          await clientPage.statusAction.click();
          await clientPage.answer(makeInactive, "Make inactive");
          await expect(shell.toast(`${name} is inactive now.`)).toBeVisible();
          await expect(clientPage.status).toHaveText("Inactive");
          await expect(clientPage.statusAction).toHaveText("Make active");
          await capture("client-inactive");

          await clientPage.statusAction.click();
          await clientPage.answer(makeActive, "Make active");
          await expect(shell.toast(`${name} is active again.`)).toBeVisible();
          await expect(clientPage.status).toHaveText("Active");
          await expect(clientPage.history.getByTestId("audit-change-summary")).toHaveText([
            `${person?.name ?? ""} changed the client ${name}.`,
            `${person?.name ?? ""} changed the client ${name}.`,
            `${person?.name ?? ""} created the client ${name}.`,
          ]);

          await setClientStatus(api, await readClient(api, id), "inactive");
          await clientPage.statusAction.click();
          await clientPage.answer(makeInactive, "Make inactive");
          await expect(clientPage.statusError).toContainText(
            "Someone else changed this client after the page was loaded. Reload the page, then try again.",
          );
          await capture("client-changed-elsewhere", clientPage.actions);
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("deletes a client after asking, and counts one deleted elsewhere as deleted", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const listPage = new ClientsPage(page);
        const clientPage = new ClientPage(page);
        const prefix = uniquePrefix("clients");
        const [mistake, gone] = [`${prefix} Mistake`, `${prefix} Gone`];
        try {
          const added = await addClient(api, registeredClient(mistake));
          const deletedElsewhere = await addClient(api, registeredClient(gone));

          await listPage.goto(`?search=${prefix}`);
          await listPage.nameLink(mistake).click();
          await expect(clientPage.heading).toHaveText(mistake);
          await clientPage.deleteAction.click();
          await expect(clientPage.confirmation(`Delete ${mistake}?`)).toContainText(
            "Delete a client that was added by mistake; it leaves the list for good, with its contacts and contracts. When the company does no more work for it, make it inactive instead.",
          );
          await capture("client-delete", clientPage.confirmation(`Delete ${mistake}?`));
          await clientPage.answer(`Delete ${mistake}?`, "Keep the client");
          await expect(clientPage.deleteAction).toBeFocused();
          expect((await api.get(clientApi(added.id))).status(), "the client kept").toBe(200);

          await clientPage.deleteAction.click();
          await clientPage.answer(`Delete ${mistake}?`, "Delete");
          await expect(shell.toast(`Deleted ${mistake}.`)).toBeVisible();
          await expect(page).toHaveURL((url) => url.pathname === clientsPath);
          await expect(listPage.heading).toBeVisible();
          expect((await api.get(clientApi(added.id))).status(), "the deleted client").toBe(404);
          await page.goBack();
          await expect(listPage.list.status, "the list the client was opened from").toHaveText(
            "Showing 1 client.",
          );
          await expect(listPage.nameLink(gone)).toBeVisible();

          await clientPage.goto(deletedElsewhere.id);
          expect((await api.delete(clientApi(deletedElsewhere.id))).status(), "deleted elsewhere").toBe(204);
          await clientPage.deleteAction.click();
          await clientPage.answer(`Delete ${gone}?`, "Delete");
          await expect(shell.toast(`${gone} is not in the list any more.`)).toContainText(
            "It had already been deleted.",
          );
          await expect(page).toHaveURL((url) => url.pathname === clientsPath);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }
});
