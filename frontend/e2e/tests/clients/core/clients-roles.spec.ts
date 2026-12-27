import { randomUUID } from "node:crypto";

import {
  addClient,
  clientApi,
  clientImportChecksApi,
  clientImportsApi,
  clientsApi,
  findClients,
  readClient,
  registeredClient,
  removeClients,
  uniqueGstin,
} from "../../../fixtures/records/client-records";
import { addContact, contactApi, contactsApi, readContacts } from "../../../fixtures/records/contact-records";
import { assignRoles, uniquePrefix } from "../../../fixtures/records/person-records";
import { expect, forEachTheme, test, themes } from "../../../fixtures/test";
import { ClientContacts } from "../../../pages/clients/core/client-contacts.page";
import { EditClientPage, NewClientPage } from "../../../pages/clients/core/client-form.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import {
  clientPath,
  clientsPath,
  ClientsPage,
  editClientPath,
  importClientsPath,
  newClientPath,
} from "../../../pages/clients/core/clients.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const noAccess = "You do not have access to this page";

test.describe("clients for a finance person", () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("finds the entry, adds a client with a contact and makes it inactive, without the audit trail", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const listPage = new ClientsPage(page);
        const newPage = new NewClientPage(page);
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("clients");
        const name = `${prefix} Private Limited`;
        await assignRoles(request, person, ["finance"]);
        try {
          await page.goto("/");
          await shell.waitUntilInteractive();
          await shell.openNavigation();
          await shell.navigationLink("Clients").click();
          await expect(page).toHaveURL((url) => url.pathname === clientsPath);
          await expect(listPage.heading).toBeVisible();

          await listPage.addLink.click();
          await expect(newPage.heading).toHaveText("Add a client");
          await expect(newPage.save).toBeEnabled();
          await newPage.gstin.fill(uniqueGstin("29"));
          await newPage.legalName.fill(name);
          await newPage.addressLine1.fill("14 Residency Road");
          await newPage.city.fill("Bengaluru");
          await newPage.pinCode.fill("560025");
          await newPage.save.click();
          await expect(shell.toast(`Added ${name}.`)).toBeVisible();
          await expect(clientPage.heading).toHaveText(name);
          await expect(clientPage.historyOrItsLoading, "the audit trail is an administrator's").toHaveCount(
            0,
          );

          await clientPage.waitUntilInteractive();
          await contacts.addButton.click();
          await contacts.name.fill("Meera Shah");
          await contacts.workEmail.fill("meera.shah@example.com");
          await contacts.save.click();
          await expect(shell.toast("Added Meera Shah.")).toBeVisible();
          await expect(contacts.names).toHaveText(["Meera Shah"]);
          await expect(contacts.change("Meera Shah")).toBeVisible();
          await expect(contacts.delete("Meera Shah")).toBeVisible();

          await clientPage.statusAction.click();
          await clientPage.answer(`Make ${name} inactive?`, "Make inactive");
          await expect(shell.toast(`${name} is inactive now.`)).toBeVisible();
          await expect(clientPage.status).toHaveText("Inactive");
          await capture("client-finance");
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("is refused by a page loaded before the role was taken away", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const prefix = uniquePrefix("clients");
    const name = `${prefix} Private Limited`;
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, registeredClient(name));
      await clientPage.goto(client.id);
      await assignRoles(request, person, ["manager"]);

      await clientPage.statusAction.click();
      await clientPage.answer(`Make ${name} inactive?`, "Make inactive");
      await expect(clientPage.statusError).toHaveText("You do not have permission to do this.");
      await clientPage.deleteAction.click();
      await clientPage.answer(`Delete ${name}?`, "Delete");
      await expect(clientPage.deleteError).toHaveText("You do not have permission to do this.");
      await expect(clientPage.status).toHaveText("Active");
      expect(await readClient(api, client.id), "the client after both refusals").toEqual(client);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });

  test("is refused every change of the contact people by a page loaded before the role was taken away", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const contacts = new ClientContacts(page);
    const prefix = uniquePrefix("clients");
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const contact = await addContact(api, client.id, {
        name: "Meera Shah",
        workEmail: "meera.shah@example.com",
      });
      await clientPage.goto(client.id);
      await assignRoles(request, person, ["manager"]);

      await contacts.addButton.click();
      await contacts.name.fill("Vikram Iyer");
      await contacts.phoneNumber.fill("+91 98200 12345");
      await contacts.save.click();
      await expect(contacts.summary).toContainText("You do not have permission to do this.");
      await contacts.cancel.click();

      await contacts.change("Meera Shah").click();
      await contacts.jobTitle.fill("Director");
      await contacts.save.click();
      await expect(contacts.summary).toContainText("You do not have permission to do this.");
      await contacts.cancel.click();

      await contacts.delete("Meera Shah").click();
      await clientPage.answer("Delete Meera Shah?", "Delete");
      await expect(contacts.refusal("Meera Shah")).toHaveText("You do not have permission to do this.");
      expect(await readContacts(api, client.id), "the contacts after the refusals").toEqual([contact]);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });

  test("is refused by the add and edit forms opened before the role was taken away", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const newPage = new NewClientPage(page);
    const editPage = new EditClientPage(page);
    const prefix = uniquePrefix("clients");
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Kept`));

      await newPage.goto();
      await newPage.gstin.fill(uniqueGstin("29"));
      await newPage.legalName.fill(`${prefix} Never added`);
      await newPage.addressLine1.fill("14 Residency Road");
      await newPage.city.fill("Bengaluru");
      await newPage.pinCode.fill("560025");
      await assignRoles(request, person, ["manager"]);
      await newPage.save.click();
      await expect(newPage.summary).toContainText("You do not have permission to do this.");

      await assignRoles(request, person, ["finance"]);
      await editPage.goto(client.id);
      await editPage.legalName.fill(`${prefix} Never changed`);
      await assignRoles(request, person, ["manager"]);
      await editPage.save.click();
      await expect(editPage.summary).toContainText("You do not have permission to do this.");

      expect(await findClients(api, prefix), "the clients after both refusals").toEqual([client]);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });
});

test.describe("clients for a manager", () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("sees the clients, their details and their contact people, and can neither add nor change one", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const listPage = new ClientsPage(page);
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("clients");
        const name = `${prefix} Private Limited`;
        await assignRoles(request, person, ["finance"]);
        try {
          const client = await addClient(api, registeredClient(name));
          const contact = await addContact(api, client.id, {
            name: "Meera Shah",
            contactFor: ["work"],
            phoneNumber: "+91 98200 12345",
          });
          const withoutContacts = await addClient(api, registeredClient(`${prefix} Without contacts`));
          await assignRoles(request, person, ["manager"]);

          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await expect(listPage.nameLink(name)).toBeVisible();
          await expect(listPage.addLink).toHaveCount(0);
          await expect(listPage.importLink).toHaveCount(0);
          await capture("clients-manager");

          await listPage.nameLink(name).click();
          await expect(clientPage.heading).toHaveText(name);
          await expect(clientPage.detail("GST number")).toHaveText(client.gstin ?? "");
          await expect(clientPage.actions).toHaveCount(0);
          await expect(clientPage.historyOrItsLoading).toHaveCount(0);
          await expect(contacts.row("Meera Shah").getByRole("definition")).toHaveText(["+919820012345"]);
          await expect(contacts.card.getByRole("button")).toHaveCount(0);
          await capture("client-manager");

          await clientPage.goto(withoutContacts.id);
          await expect(contacts.empty).toHaveText("No contact people are recorded yet.");
          await expect(contacts.card.getByRole("button")).toHaveCount(0);

          for (const path of [newClientPath, importClientsPath, editClientPath(client.id)]) {
            await page.goto(path);
            await expect(page.getByRole("heading", { name: noAccess, level: 1 }), path).toBeVisible();
            await expect(page, path).toHaveTitle("No access · ERP-AI-Pro");
          }

          const { version } = client;
          const answers = [
            {
              request: "an addition",
              response: await api.post(clientsApi, {
                headers: { "Idempotency-Key": randomUUID() },
                data: registeredClient(`${prefix} Refused`),
              }),
            },
            {
              request: "a check of a file",
              response: await api.post(clientImportChecksApi, {
                data: { clients: [registeredClient(`${prefix} Refused`)] },
              }),
            },
            {
              request: "an addition from a file",
              response: await api.post(clientImportsApi, {
                headers: { "Idempotency-Key": randomUUID() },
                data: { clients: [registeredClient(`${prefix} Refused`)] },
              }),
            },
            {
              request: "a change",
              response: await api.put(clientApi(client.id), {
                data: { ...registeredClient(`${prefix} Refused`), version },
              }),
            },
            {
              request: "a new status",
              response: await api.put(`${clientApi(client.id)}/status`, {
                data: { status: "inactive", version },
              }),
            },
            { request: "a deletion", response: await api.delete(clientApi(client.id)) },
            {
              request: "an addition of a contact",
              response: await api.post(contactsApi(client.id), {
                headers: { "Idempotency-Key": randomUUID() },
                data: { name: "Vikram Iyer", phoneNumber: "+91 98200 54321" },
              }),
            },
            {
              request: "a change of a contact",
              response: await api.put(contactApi(client.id, contact.id), {
                data: { name: "Meera Rao", phoneNumber: "+91 98200 12345", version: contact.version },
              }),
            },
            {
              request: "a deletion of a contact",
              response: await api.delete(contactApi(client.id, contact.id)),
            },
          ];
          for (const { request: asked, response } of answers) {
            expect(response.status(), asked).toBe(403);
            expect(await response.json(), asked).toMatchObject({ code: "request.forbidden" });
          }
          expect(await readContacts(api, client.id), "the contacts after the refusals").toEqual([contact]);
        } finally {
          await assignRoles(request, person, ["finance"]);
          await removeClients(api, prefix);
        }
      });
    });
  }
});

test.describe("clients for an employee", () => {
  forEachTheme(
    "leaves the entry out of the navigation and tells them they have no access to the pages",
    async ({ page, capture }) => {
      const shell = new AppShell(page);
      const listPage = new ClientsPage(page);

      await page.goto(clientsPath);
      await expect(page.getByRole("heading", { name: noAccess, level: 1 })).toBeVisible();
      await expect(page).toHaveTitle("No access · ERP-AI-Pro");
      await expect(listPage.listCard).toHaveCount(0);
      await expect(listPage.addLink).toHaveCount(0);
      await capture("clients-no-access");
      await shell.openNavigation();
      await expect(shell.primaryNavigation).toBeVisible();
      await expect(shell.navigationLink("Clients")).toHaveCount(0);
      await shell.closeDrawer();

      const id = randomUUID();
      for (const path of [newClientPath, importClientsPath, clientPath(id), editClientPath(id)]) {
        await page.goto(path);

        await expect(page.getByRole("heading", { name: noAccess, level: 1 }), path).toBeVisible();
        await expect(page, path).toHaveTitle("No access · ERP-AI-Pro");
      }
    },
  );

  test("the API refuses them the list, a client and its contact people", async ({ api }) => {
    const id = randomUUID();
    for (const path of [clientsApi, clientApi(id), contactsApi(id), contactApi(id, randomUUID())]) {
      const response = await api.get(path);
      expect(response.status(), path).toBe(403);
      expect(await response.json(), path).toMatchObject({ code: "request.forbidden" });
    }
  });
});
