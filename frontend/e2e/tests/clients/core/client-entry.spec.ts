import type { Page } from "@playwright/test";

import {
  addClient,
  clientApi,
  findClients,
  overseasClient,
  readClient,
  registeredClient,
  removeClients,
  uniqueGstin,
} from "../../../fixtures/records/client-records";
import { uniquePrefix } from "../../../fixtures/records/person-records";
import { expect, test, themes } from "../../../fixtures/test";
import {
  EditClientPage,
  isSaveRequest,
  NewClientPage,
  type KindChoice,
} from "../../../pages/clients/core/client-form.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import {
  clientPath,
  clientsPath,
  ClientsPage,
  editClientPath,
  newClientPath,
} from "../../../pages/clients/core/clients.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const addedClientPath = /^\/clients\/core\/clients\/([0-9a-f-]{36})$/;

const fieldsWithGstNumber = [
  "GST number (GSTIN) (required)",
  "Legal name (required)",
  "Trade name",
  "Address line 1 (required)",
  "Address line 2",
  "City (required)",
  "State",
  "PIN code (required)",
  "Email for invoices",
  "Phone",
  "Payment due (days) (required)",
  "TAN",
];

const fieldsOfEachKind: readonly { readonly kind: KindChoice; readonly fields: readonly string[] }[] = [
  { kind: "Business in India with a GST number", fields: fieldsWithGstNumber },
  {
    kind: "Client in India without a GST number",
    fields: [
      "Legal name (required)",
      "Trade name",
      "Address line 1 (required)",
      "Address line 2",
      "City (required)",
      "State (required)",
      "PIN code (required)",
      "Email for invoices",
      "Phone",
      "Payment due (days) (required)",
      "TAN",
    ],
  },
  { kind: "SEZ unit or developer", fields: fieldsWithGstNumber },
  {
    kind: "Client outside India",
    fields: [
      "Legal name (required)",
      "Trade name",
      "Address line 1 (required)",
      "Address line 2",
      "City (required)",
      "Postal code",
      "Country (required)",
      "Email for invoices",
      "Phone",
      "Currency (required)",
      "Payment due (days) (required)",
    ],
  },
];

function watchSaves(page: Page, pathname: string): { count: () => number } {
  let count = 0;
  page.on("request", (request) => {
    if (isSaveRequest(request, pathname)) count += 1;
  });
  return { count: () => count };
}

test.describe("adding and changing clients", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("adds a business after refusing an empty form and a GST number another client has", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const listPage = new ClientsPage(page);
        const newPage = new NewClientPage(page);
        const clientPage = new ClientPage(page);
        const prefix = uniquePrefix("clients");
        const name = `${prefix} Private Limited`;
        const [taken, gstin] = [uniqueGstin("27"), uniqueGstin("29")];
        const saves = watchSaves(page, newClientPath);
        try {
          await addClient(api, registeredClient(`${prefix} First`, { gstin: taken }));

          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await listPage.addLink.click();
          await expect(newPage.heading).toHaveText("Add a client");
          await expect(newPage.save).toBeEnabled();
          await expect(page).toHaveTitle("Add a client · ERP-AI-Pro");
          await expect(newPage.form).toMatchAriaSnapshot(`
            - form "Add a client":
              - group "Who the client is":
                - heading "Who the client is" [level=2]
              - group "Address for invoices":
                - heading "Address for invoices" [level=2]
              - group "Contact":
                - heading "Contact" [level=2]
              - group "Invoices and payment":
                - heading "Invoices and payment" [level=2]
              - button "Add the client"
              - link "Cancel":
                - /url: ${clientsPath}
          `);
          await expect(newPage.paymentDays).toHaveValue("30");
          await capture("new-client");

          await newPage.save.click();
          await expect(newPage.gstin).toBeFocused();
          for (const [box, message] of [
            [newPage.gstin, "Enter the GSTIN."],
            [newPage.legalName, "Enter the legal name."],
            [newPage.addressLine1, "Enter the first line of the address."],
            [newPage.city, "Enter the city."],
            [newPage.pinCode, "Enter the PIN code."],
          ] as const) {
            await expect(box, message).toHaveAttribute("aria-invalid", "true");
            await expect(newPage.fieldOf(box)).toContainText(message);
          }
          expect(saves.count(), "Server Function calls").toBe(0);
          await capture("new-client-refused-in-the-browser");

          await newPage.kindChoice("Client outside India").click();
          await expect(newPage.postalCode, "the box that asked for a PIN code").not.toHaveAttribute(
            "aria-invalid",
          );
          await expect(newPage.fieldOf(newPage.postalCode)).not.toContainText("Enter the PIN code.");
          await newPage.kindChoice("Business in India with a GST number").click();

          await newPage.gstin.fill(taken);
          await expect(newPage.state, "the State the GST number starts with").toHaveValue("27 Maharashtra");
          await expect(newPage.state).not.toBeEditable();
          await expect(newPage.fieldOf(newPage.state).getByRole("button")).toHaveCount(0);
          await newPage.legalName.fill(name);
          await newPage.tradeName.fill("Residency Works");
          await newPage.addressLine1.fill("14 Residency Road");
          await newPage.addressLine2.fill("Third floor");
          await newPage.city.fill("Bengaluru");
          await newPage.pinCode.fill("560 025");
          await newPage.email.fill("accounts@example.com");
          await newPage.phone.fill("080 2222 3333");
          await newPage.paymentDays.fill("45");
          await newPage.tan.fill("BLRA12345B");
          await newPage.save.click();
          await expect(newPage.summary).toBeFocused();
          await expect(newPage.summary).toContainText(`The client ${prefix} First already has this GSTIN.`);
          await capture("new-client-gst-number-taken");

          await newPage.gstin.fill(gstin);
          await expect(newPage.state).toHaveValue("29 Karnataka");
          await newPage.save.click();

          await expect(shell.toast(`Added ${name}.`)).toBeVisible();
          await expect(page).toHaveURL((url) => addedClientPath.test(url.pathname));
          const id = addedClientPath.exec(new URL(page.url()).pathname)?.[1] ?? "";
          await expect(clientPage.heading).toHaveText(name);
          await expect(page).toHaveTitle(`${name} · ERP-AI-Pro`);
          await expect(clientPage.details).toMatchAriaSnapshot(`
            - heading "Who the client is" [level=2]
            - term: Kind of client
            - definition: In India, with a GST number
            - term: GST number
            - definition: "${gstin}"
            - term: Legal name
            - definition: ${name}
            - term: Trade name
            - definition: Residency Works
            - heading "Address for invoices" [level=2]
            - term: Address
            - definition: 14 Residency Road Third floor Bengaluru 560025
            - term: State
            - definition: Karnataka
            - heading "Contact" [level=2]
            - term: Email for invoices
            - definition: accounts@example.com
            - term: Phone
            - definition: "+918022223333"
            - heading "Invoices and payment" [level=2]
            - term: Currency
            - definition: Rupees (INR)
            - term: Payment due
            - definition: 45 days after the invoice date
            - term: TAN
            - definition: BLRA12345B
          `);
          await expect(clientPage.history.getByTestId("audit-change-summary")).toHaveText([
            `${person?.name ?? ""} created the client ${name}.`,
          ]);
          await expect(clientPage.historyLink).toHaveAttribute("href", `/platform/audit?record=${id}`);
          await capture("client");

          await page.goBack();
          await expect(page, "the form leaves the history once its client is added").toHaveURL(
            (url) => url.pathname === clientsPath,
          );
          await expect(
            listPage.nameLink(name),
            "the list behind the form shows the new client",
          ).toBeVisible();
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("asks each kind of client only for what it needs", async ({ page, api, capture }) => {
        test.slow();
        const shell = new AppShell(page);
        const newPage = new NewClientPage(page);
        const clientPage = new ClientPage(page);
        const prefix = uniquePrefix("clients");
        try {
          await newPage.goto();
          for (const { kind, fields } of fieldsOfEachKind) {
            await newPage.kindChoice(kind).click();
            await expect(newPage.kindChoice(kind)).toBeChecked();
            await expect.poll(() => newPage.fields(), kind).toEqual(fields);
          }

          await newPage.save.click();
          await expect(newPage.legalName).toBeFocused();
          await expect(newPage.fieldOf(newPage.country)).toContainText("Choose the country.");
          await expect(newPage.fieldOf(newPage.currency)).toContainText("Choose the currency.");
          await capture("new-client-outside-india");

          await newPage.legalName.fill(`${prefix} Abroad`);
          await newPage.addressLine1.fill("500 Market Street");
          await newPage.city.fill("San Francisco");
          await newPage.choose(newPage.country, "IN", "India (IN)");
          await newPage.choose(newPage.currency, "USD", "USD US Dollar");
          await newPage.save.click();
          await expect(newPage.fieldOf(newPage.country)).toContainText("Choose a country outside India.");
          await newPage.choose(newPage.country, "US", "United States of America (US)");
          await newPage.save.click();
          await expect(shell.toast(`Added ${prefix} Abroad.`)).toBeVisible();
          await expect(clientPage.heading).toHaveText(`${prefix} Abroad`);
          await expect(clientPage.detail("Country")).toHaveText("United States of America");
          await expect(clientPage.detail("Currency")).toHaveText("USD");
          await expect(clientPage.detail("Phone")).toHaveText("Not given");
          await expect(clientPage.details.getByRole("term")).toHaveText([
            "Kind of client",
            "Legal name",
            "Trade name",
            "Address",
            "Country",
            "Email for invoices",
            "Phone",
            "Currency",
            "Payment due",
          ]);
          await capture("client-outside-india", clientPage.details);
          await shell.waitUntilLoaded();

          await newPage.goto();
          await newPage.kindChoice("Client in India without a GST number").click();
          await newPage.legalName.fill(`${prefix} Person`);
          await newPage.addressLine1.fill("7 Marine Drive");
          await newPage.city.fill("Mumbai");
          await newPage.pinCode.fill("040002");
          await newPage.save.click();
          await expect(newPage.state, "the first wrong box a person meets").toBeFocused();
          await expect(newPage.fieldOf(newPage.state)).toContainText("Choose the State or Union Territory.");
          await expect(newPage.fieldOf(newPage.pinCode)).toContainText(
            "Enter a 6-digit PIN code that does not start with 0.",
          );
          await capture("new-client-without-gst-number");
          await newPage.choose(newPage.state, "27", "27 Maharashtra");
          await newPage.pinCode.fill("400002");
          await newPage.save.click();
          await expect(shell.toast(`Added ${prefix} Person.`)).toBeVisible();
          await expect(clientPage.heading).toHaveText(`${prefix} Person`);
          await expect(clientPage.detail("Kind of client")).toHaveText("In India, no GST number");
          await expect(clientPage.detail("State")).toHaveText("Maharashtra");
          await shell.waitUntilLoaded();

          const gstin = uniqueGstin("24");
          await newPage.goto();
          await newPage.kindChoice("SEZ unit or developer").click();
          await newPage.gstin.fill(gstin);
          await newPage.legalName.fill(`${prefix} Zone`);
          await newPage.addressLine1.fill("Plot 9, Export Promotion Zone");
          await newPage.city.fill("Gandhidham");
          await newPage.pinCode.fill("370230");
          await newPage.save.click();
          await expect(shell.toast(`Added ${prefix} Zone.`)).toBeVisible();
          await expect(clientPage.heading).toHaveText(`${prefix} Zone`);
          await expect(clientPage.detail("Kind of client")).toHaveText("SEZ unit or developer");
          await expect(clientPage.detail("GST number")).toHaveText(gstin);
          await expect(clientPage.detail("State")).toHaveText("Gujarat");
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("changes a client and its kind, and refuses a change made from an old version", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const listPage = new ClientsPage(page);
        const clientPage = new ClientPage(page);
        const editPage = new EditClientPage(page);
        const prefix = uniquePrefix("clients");
        const name = `${prefix} Abroad`;
        const gstin = uniqueGstin("07");
        try {
          const { id } = await addClient(
            api,
            overseasClient(name, { postalCode: "94105", phoneNumber: "+14155550100" }),
          );

          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await listPage.nameLink(name).click();
          await expect(clientPage.heading).toHaveText(name);
          await clientPage.edit.click();
          await expect(page).toHaveURL((url) => url.pathname === editClientPath(id));
          await expect(editPage.heading).toHaveText(`Edit ${name}`);
          await expect(page).toHaveTitle(`Edit ${name} · ERP-AI-Pro`);
          await expect(editPage.save).toBeEnabled();
          await expect(editPage.kindChoice("Client outside India")).toBeChecked();
          await expect(editPage.legalName).toHaveValue(name);
          await expect(editPage.postalCode).toHaveValue("94105");
          await expect(editPage.country).toHaveValue("United States of America (US)");
          await expect(editPage.currency).toHaveValue("USD US Dollar");
          await expect(editPage.paymentDays).toHaveValue("45");
          await capture("edit-client");

          await editPage.paymentDays.fill("366");
          await editPage.save.click();
          await expect(editPage.paymentDays).toBeFocused();
          await expect(editPage.fieldOf(editPage.paymentDays)).toContainText(
            "Enter a whole number of days from 0 to 365.",
          );

          await editPage.kindChoice("Business in India with a GST number").click();
          await editPage.save.click();
          await expect(editPage.gstin, "the first wrong box a person meets").toBeFocused();
          await expect(editPage.fieldOf(editPage.gstin)).toContainText("Enter the GSTIN.");
          await editPage.gstin.fill(gstin);
          await editPage.addressLine1.fill("22 Barakhamba Road");
          await editPage.city.fill("New Delhi");
          await editPage.pinCode.fill("110001");
          await editPage.paymentDays.fill("15");
          await editPage.save.click();
          await expect(shell.toast(`Saved the details of ${name}.`)).toBeVisible();
          await expect(page).toHaveURL((url) => url.pathname === clientPath(id));
          await expect(clientPage.detail("Kind of client")).toHaveText("In India, with a GST number");
          await expect(clientPage.detail("GST number")).toHaveText(gstin);
          await expect(clientPage.detail("State")).toHaveText("Delhi");
          await expect(clientPage.detail("Currency")).toHaveText("Rupees (INR)");
          await expect(clientPage.detail("Payment due")).toHaveText("15 days after the invoice date");
          await expect(clientPage.history.getByTestId("audit-change-summary")).toHaveText([
            `${person?.name ?? ""} changed the client ${name}.`,
            `${person?.name ?? ""} created the client ${name}.`,
          ]);

          await page.goBack();
          await expect(page, "the form leaves the history once its client is saved").toHaveURL(
            (url) => url.pathname === clientPath(id),
          );
          await page.goBack();
          await expect(listPage.row(name), "the list the person came from").toContainText(gstin);
          await shell.waitUntilLoaded();

          await editPage.goto(id);
          const current = await readClient(api, id);
          const elsewhere = await api.put(clientApi(id), {
            data: { ...registeredClient(name, { gstin }), paymentDays: 60, version: current.version },
          });
          expect(elsewhere.status(), "the change made elsewhere").toBe(200);
          await editPage.paymentDays.fill("20");
          await editPage.save.click();
          await expect(editPage.summary).toBeFocused();
          await expect(editPage.summary).toContainText(
            "Someone else changed this client after the page was loaded, or another client is being saved right now. Try once more; if this message comes back, reload the page and make your changes again.",
          );
          await capture("edit-client-changed-elsewhere");
          expect((await readClient(api, id)).paymentDays, "the change made elsewhere kept").toBe(60);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("says that no State has the code a GST number starts with, and refuses its client", async ({
    page,
    api,
  }) => {
    const newPage = new NewClientPage(page);
    const prefix = uniquePrefix("clients");
    try {
      await newPage.goto();
      await newPage.gstin.fill(uniqueGstin("72"));
      await expect(newPage.state).toHaveValue("72 (no State has this code)");
      await newPage.legalName.fill(`${prefix} Private Limited`);
      await newPage.addressLine1.fill("14 Residency Road");
      await newPage.city.fill("Bengaluru");
      await newPage.pinCode.fill("560025");
      await newPage.save.click();
      await expect(newPage.fieldOf(newPage.gstin)).toContainText(
        "The first two digits of the GSTIN are the GST code of no State or Union Territory today.",
      );
      expect(await findClients(api, prefix), "the clients added").toEqual([]);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("keeps the optional details of a client when something else is changed", async ({ page, api }) => {
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const editPage = new EditClientPage(page);
    const prefix = uniquePrefix("clients");
    const name = `${prefix} Private Limited`;
    const optional = {
      tradeName: "Residency Works",
      addressLine2: "Third floor",
      invoiceEmail: "accounts@example.com",
      phoneNumber: "+918022223333",
      tan: "BLRA12345B",
    };
    try {
      const { id } = await addClient(api, registeredClient(name, optional));

      await editPage.goto(id);
      await expect(editPage.tradeName).toHaveValue(optional.tradeName);
      await expect(editPage.addressLine2).toHaveValue(optional.addressLine2);
      await expect(editPage.email).toHaveValue(optional.invoiceEmail);
      await expect(editPage.phone).toHaveValue(optional.phoneNumber);
      await expect(editPage.tan).toHaveValue(optional.tan);
      await editPage.paymentDays.fill("60");
      await editPage.save.click();
      await expect(shell.toast(`Saved the details of ${name}.`)).toBeVisible();
      await expect(clientPage.detail("Payment due")).toHaveText("60 days after the invoice date");

      expect(await readClient(api, id)).toMatchObject({ ...optional, paymentDays: 60 });
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("Cancel leaves the add page for the list and the edit page for the client, saving nothing", async ({
    page,
    api,
  }) => {
    const listPage = new ClientsPage(page);
    const clientPage = new ClientPage(page);
    const newPage = new NewClientPage(page);
    const editPage = new EditClientPage(page);
    const prefix = uniquePrefix("clients");
    try {
      const { id, version } = await addClient(api, registeredClient(`${prefix} Kept`));
      const additions = watchSaves(page, newClientPath);
      const changes = watchSaves(page, editClientPath(id));

      await newPage.goto();
      await newPage.legalName.fill(`${prefix} Never added`);
      await newPage.cancel.click();
      await expect(page).toHaveURL((url) => url.pathname === clientsPath);
      await expect(listPage.heading).toBeVisible();
      await new AppShell(page).waitUntilLoaded();

      await editPage.goto(id);
      await editPage.legalName.fill(`${prefix} Never changed`);
      await editPage.cancel.click();
      await expect(page).toHaveURL((url) => url.pathname === clientPath(id));
      await expect(clientPage.heading).toHaveText(`${prefix} Kept`);

      expect(additions.count() + changes.count(), "Server Function calls").toBe(0);
      expect((await readClient(api, id)).version, "the client unchanged").toBe(version);
    } finally {
      await removeClients(api, prefix);
    }
  });
});
