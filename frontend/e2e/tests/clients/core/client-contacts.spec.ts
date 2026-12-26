import type { Locator } from "@playwright/test";

import {
  addClient,
  clientApi,
  registeredClient,
  removeClients,
} from "../../../fixtures/records/client-records";
import {
  addContact,
  changeContact,
  contactApi,
  readContacts,
} from "../../../fixtures/records/contact-records";
import { uniquePrefix } from "../../../fixtures/records/person-records";
import { triesToCloseWhileSaving } from "../../../fixtures/saving-dialogs";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { expect, test, themes } from "../../../fixtures/test";
import { ClientContacts } from "../../../pages/clients/core/client-contacts.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const phoneOrEmailMissing = "Enter a phone number or a work email.";

const meeraHasThisEmail = "The contact Meera Shah of this client already has this email.";

const nameWithoutABreak = "accountspayable.department@bharatsteelsengineeringworks.example.com";

async function expectNothingWiderThan(box: Locator): Promise<void> {
  expect(
    await box.evaluate((element) => element.scrollWidth - element.clientWidth),
    "how far the text runs out of its box",
  ).toBeLessThanOrEqual(0);
}

test.describe("the contact people of a client", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("lists them by name, with what each is the contact for and how to reach them", async ({
        page,
        api,
        capture,
      }) => {
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("contacts");
        try {
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));

          await clientPage.goto(client.id);
          await expect(contacts.heading).toBeVisible();
          await expect(contacts.empty).toMatchAriaSnapshot(`
            - text: No contact people are recorded yet. Add the first one with Add a contact.
          `);
          await capture("client-contacts-none", contacts.card);

          await addContact(api, client.id, {
            name: "Vikram Iyer",
            contactFor: [],
            phoneNumber: "+44 20 7946 0958",
          });
          await addContact(api, client.id, {
            name: "Meera Shah",
            jobTitle: "Accounts manager",
            contactFor: ["agreements", "invoices"],
            workEmail: "meera.shah@example.com",
            phoneNumber: "080 2345 6789",
          });
          await clientPage.goto(client.id);

          await expect(contacts.names).toHaveText(["Meera Shah", "Vikram Iyer"]);
          await expect(contacts.row("Meera Shah")).toMatchAriaSnapshot(`
            - listitem:
              - paragraph: Meera Shah
              - paragraph: Accounts manager
              - button "Change Meera Shah"
              - button "Delete Meera Shah"
              - list "Contact for":
                - listitem: Invoices and payments
                - listitem: Signing agreements
              - term: Work email
              - definition: meera.shah@example.com
              - term: Phone number
              - definition: "+918023456789"
          `);
          await expect(contacts.row("Vikram Iyer")).toMatchAriaSnapshot(`
            - listitem:
              - paragraph: Vikram Iyer
              - button "Change Vikram Iyer"
              - button "Delete Vikram Iyer"
              - list "Contact for":
                - listitem: General contact
              - term: Phone number
              - definition: "+442079460958"
          `);
          await capture("client-contacts", contacts.card);
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("adds one, refusing a contact nobody can reach and an email used twice at the client", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("contacts");
        const clientName = `${prefix} Private Limited`;
        try {
          const client = await addClient(api, registeredClient(clientName));
          await addContact(api, client.id, { name: "Vikram Iyer", workEmail: "accounts@example.com" });

          await clientPage.goto(client.id);
          await contacts.addButton.click();
          await expect(contacts.dialog).toMatchAriaSnapshot(`
            - dialog "Add a contact":
              - heading "Add a contact" [level=2]
              - paragraph: A person at this client the company writes to or calls.
              - group:
                - text: Name
                - textbox "Name" [required]
              - group:
                - text: Job title
                - textbox "Job title"
                - paragraph: Optional.
              - group "Contact for":
                - text: Contact for
                - paragraph: Tick any of them. With none ticked, it is a general contact.
                - checkbox "Invoices and payments"
                - text: Invoices and payments
                - checkbox "The work itself"
                - text: The work itself
                - checkbox "Signing agreements"
                - text: Signing agreements
              - group:
                - text: Work email
                - textbox "Work email"
                - paragraph: Optional when you enter a phone number.
              - group:
                - text: Phone number
                - textbox "Phone number"
                - paragraph: Optional when you enter a work email. With + and the country code, or a 10-digit Indian number with its area code.
              - button "Cancel"
              - button "Add the contact"
              - button "Close"
          `);
          await capture("client-contacts-add", contacts.dialog);

          await contacts.save.click();
          await expect(contacts.name).toBeFocused();
          await expect(contacts.dialog.getByText("Enter the contact's name.")).toBeVisible();
          await expect(contacts.phoneNumber).toHaveAccessibleDescription(new RegExp(phoneOrEmailMissing));
          await expect(contacts.workEmail).not.toHaveAttribute("aria-invalid", "true");
          await capture("client-contacts-add-refused-in-the-browser", contacts.dialog);

          await contacts.name.fill("  Meera Shah ");
          await contacts.workEmail.fill("meera.shah");
          await expect(contacts.dialog.getByText(phoneOrEmailMissing)).toHaveCount(0);
          await contacts.save.click();
          await expect(contacts.workEmail).toBeFocused();
          await expect(contacts.workEmail).toHaveAttribute("aria-invalid", "true");
          await expect(contacts.phoneNumber).not.toHaveAttribute("aria-invalid", "true");

          await contacts.workEmail.fill("ACCOUNTS@example.com");
          await contacts.save.click();
          await expect(contacts.summary).toBeFocused();
          await expect(contacts.summary).toContainText(
            "The contact Vikram Iyer of this client already has this email.",
          );
          await expect(contacts.workEmail).toHaveAccessibleDescription(
            /The contact Vikram Iyer of this client already has this email\./,
          );
          await capture("client-contacts-email-taken", contacts.dialog);
          expect(await readContacts(api, client.id), "the contacts after the refusals").toHaveLength(1);

          await contacts.workEmail.fill("");
          await contacts.phoneNumber.fill("98200 12345");
          await contacts.jobTitle.fill("Accounts manager");
          await contacts.purpose("Signing agreements").click();
          await contacts.contactFor.getByText("Invoices and payments").click();
          await contacts.save.click();
          await expect(contacts.dialog).toHaveCount(0);
          await expect(shell.toast("Added Meera Shah.")).toBeVisible();
          await expect(contacts.addButton).toBeFocused();
          await expect(contacts.names).toHaveText(["Meera Shah", "Vikram Iyer"]);
          await expect(contacts.row("Meera Shah").getByRole("listitem")).toHaveText([
            "Invoices and payments",
            "Signing agreements",
          ]);
          await expect(contacts.row("Meera Shah").getByRole("definition")).toHaveText(["+919820012345"]);
          await expect(clientPage.history.getByTestId("audit-change-summary")).toHaveText([
            `${person?.name ?? ""} created the contact Meera Shah of ${clientName}.`,
            `${person?.name ?? ""} created the contact Vikram Iyer of ${clientName}.`,
            `${person?.name ?? ""} created the client ${clientName}.`,
          ]);
          await capture("client-with-contacts");
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("changes one, and refuses a change to a contact someone else changed first", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("contacts");
        const clientName = `${prefix} Private Limited`;
        try {
          const client = await addClient(api, registeredClient(clientName));
          await addContact(api, client.id, {
            name: "Asha Menon",
            jobTitle: "Plant head",
            contactFor: ["work"],
            workEmail: "asha.menon@example.com",
          });
          await addContact(api, client.id, {
            name: "Meera Shah",
            workEmail: "meera.shah@example.com",
            phoneNumber: "+91 98200 12345",
          });

          await clientPage.goto(client.id);
          await contacts.change("Asha Menon").click();
          await expect(contacts.dialog.getByRole("heading", { level: 2 })).toHaveText("Change Asha Menon");
          await expect(contacts.name).toHaveValue("Asha Menon");
          await expect(contacts.jobTitle).toHaveValue("Plant head");
          await expect(contacts.purpose("Invoices and payments")).not.toBeChecked();
          await expect(contacts.purpose("The work itself")).toBeChecked();
          await expect(contacts.purpose("Signing agreements")).not.toBeChecked();
          await expect(contacts.workEmail).toHaveValue("asha.menon@example.com");
          await expect(contacts.phoneNumber).toHaveValue("");
          await capture("client-contacts-change", contacts.dialog);

          await contacts.workEmail.fill("meera.shah@example.com");
          await contacts.save.click();
          await expect(contacts.summary).toBeFocused();
          await expect(contacts.summary).toContainText(meeraHasThisEmail);
          await expect(contacts.workEmail).toHaveAccessibleDescription(new RegExp(meeraHasThisEmail));

          await contacts.workEmail.fill("asha.menon@example.com");
          await contacts.name.fill("Usha Menon");
          await contacts.purpose("The work itself").click();
          const release = await holdServerFunctionCalls(page, clientPath(client.id));
          await contacts.save.click();
          await expect(contacts.save).toHaveAttribute("aria-busy", "true");
          await triesToCloseWhileSaving(page, contacts.dialog, [contacts.close, contacts.cancel]);
          release();
          await expect(contacts.dialog).toHaveCount(0);
          await expect(shell.toast("Saved Usha Menon.")).toBeVisible();
          await expect(contacts.names).toHaveText(["Meera Shah", "Usha Menon"]);
          await expect(contacts.change("Usha Menon")).toBeFocused();
          await expect(contacts.row("Usha Menon").getByRole("listitem")).toHaveText(["General contact"]);
          await expect(clientPage.history.getByTestId("audit-change-summary").first()).toHaveText(
            `${person?.name ?? ""} changed the contact Usha Menon of ${clientName}.`,
          );

          const [meera] = await readContacts(api, client.id);
          if (meera === undefined) throw new Error("The client has lost its first contact.");
          await contacts.change("Meera Shah").click();
          await changeContact(api, client.id, meera, { name: "Meera Shah", phoneNumber: "+91 98200 54321" });
          await contacts.jobTitle.fill("Director");
          await contacts.save.click();
          await expect(contacts.summary).toBeFocused();
          await expect(contacts.summary).toContainText(
            "Someone else changed this contact after the page was loaded",
          );
          await capture("client-contacts-changed-elsewhere", contacts.dialog);
          await contacts.close.click();
          await expect(contacts.change("Meera Shah")).toBeFocused();
          expect(
            (await readContacts(api, client.id))[0],
            "the contact as the other person left it",
          ).toMatchObject({
            jobTitle: null,
            phoneNumber: "+919820054321",
          });
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("deletes one after asking, and counts one deleted elsewhere as deleted", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contacts = new ClientContacts(page);
        const prefix = uniquePrefix("contacts");
        const clientName = `${prefix} Private Limited`;
        try {
          const client = await addClient(api, registeredClient(clientName));
          await addContact(api, client.id, { name: "Meera Shah", phoneNumber: "+91 98200 12345" });
          const vikram = await addContact(api, client.id, {
            name: "Vikram Iyer",
            workEmail: "vikram.iyer@example.com",
          });

          await clientPage.goto(client.id);
          await contacts.delete("Meera Shah").click();
          const question = clientPage.confirmation("Delete Meera Shah?");
          await expect(question).toMatchAriaSnapshot(`
            - alertdialog "Delete Meera Shah?":
              - heading "Delete Meera Shah?" [level=2]
              - paragraph: Meera Shah leaves the contact people of this client for good.
              - button "Keep the contact"
              - button "Delete"
          `);
          await capture("client-contacts-delete", question);
          await clientPage.answer("Delete Meera Shah?", "Keep the contact");
          await expect(contacts.delete("Meera Shah")).toBeFocused();
          expect(await readContacts(api, client.id), "the contacts after the question").toHaveLength(2);

          await contacts.delete("Meera Shah").click();
          await clientPage.answer("Delete Meera Shah?", "Delete");
          await expect(shell.toast("Deleted Meera Shah.")).toBeVisible();
          await expect(contacts.names).toHaveText(["Vikram Iyer"]);
          await expect(contacts.heading).toBeFocused();
          await expect(clientPage.history.getByTestId("audit-change-summary").first()).toHaveText(
            `${person?.name ?? ""} deleted the contact Meera Shah of ${clientName}.`,
          );

          expect((await api.delete(contactApi(client.id, vikram.id))).status(), "deleted elsewhere").toBe(
            204,
          );
          await contacts.delete("Vikram Iyer").click();
          await clientPage.answer("Delete Vikram Iyer?", "Delete");
          await expect(shell.toast("Vikram Iyer is not in the list any more.")).toContainText(
            "The contact had already been deleted.",
          );
          await expect(contacts.empty).toBeVisible();
          await expect(contacts.heading).toBeFocused();
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("adds, changes and deletes one with the keyboard alone, and keeps the form open while it saves", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const contacts = new ClientContacts(page);
    const prefix = uniquePrefix("contacts");
    const press = (key: string) => page.keyboard.press(key);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      await clientPage.goto(client.id);

      await contacts.addButton.focus();
      await press("Shift+Tab");
      await expect(contacts.addButton).not.toBeFocused();
      await press("Tab");
      await expect(contacts.addButton).toBeFocused();
      await press("Enter");
      await expect(contacts.name).toBeFocused();
      await press("Escape");
      await expect(contacts.dialog).toHaveCount(0);
      await expect(contacts.addButton).toBeFocused();

      await press("Enter");
      await expect(contacts.name).toBeFocused();
      await page.keyboard.type("Meera Shah");
      await press("Tab");
      await expect(contacts.jobTitle).toBeFocused();
      await page.keyboard.type("Plant head");
      await press("Tab");
      await expect(contacts.purpose("Invoices and payments")).toBeFocused();
      await press("Space");
      await expect(contacts.purpose("Invoices and payments")).toBeChecked();
      await press("Space");
      await expect(contacts.purpose("Invoices and payments")).not.toBeChecked();
      await press("Tab");
      await expect(contacts.purpose("The work itself")).toBeFocused();
      await press("Space");
      await expect(contacts.purpose("The work itself")).toBeChecked();
      await press("Tab");
      await expect(contacts.purpose("Signing agreements")).toBeFocused();
      await press("Tab");
      await expect(contacts.workEmail).toBeFocused();
      await page.keyboard.type("meera.shah@example.com");
      await press("Tab");
      await expect(contacts.phoneNumber).toBeFocused();
      await page.keyboard.type("98200 12345");
      await press("Tab");
      await expect(contacts.cancel).toBeFocused();
      await press("Tab");
      await expect(contacts.save).toBeFocused();

      const release = await holdServerFunctionCalls(page, clientPath(client.id));
      await press("Enter");
      await expect(contacts.save).toHaveAttribute("aria-busy", "true");
      await triesToCloseWhileSaving(page, contacts.dialog, [contacts.close, contacts.cancel]);
      release();
      await expect(contacts.dialog).toHaveCount(0);
      await expect(shell.toast("Added Meera Shah.")).toBeVisible();
      await expect(contacts.addButton).toBeFocused();
      await expect(contacts.row("Meera Shah").getByRole("listitem")).toHaveText(["The work itself"]);
      await expect(contacts.row("Meera Shah").getByRole("definition")).toHaveText([
        "meera.shah@example.com",
        "+919820012345",
      ]);

      await press("Tab");
      await expect(contacts.change("Meera Shah")).toBeFocused();
      await press("Enter");
      await expect(contacts.name).toBeFocused();
      await press("Shift+Tab");
      await expect(contacts.close).toBeFocused();
      await press("Space");
      await expect(contacts.dialog).toHaveCount(0);
      await expect(contacts.change("Meera Shah")).toBeFocused();

      await press("Enter");
      await expect(contacts.name).toBeFocused();
      await press("Shift+Tab");
      await press("Shift+Tab");
      await press("Shift+Tab");
      await expect(contacts.cancel).toBeFocused();
      await press("Enter");
      await expect(contacts.dialog).toHaveCount(0);
      await expect(contacts.change("Meera Shah")).toBeFocused();

      await press("Enter");
      await expect(contacts.name).toBeFocused();
      await press("ControlOrMeta+A");
      await page.keyboard.type("Meera Rao");
      await press("Enter");
      await expect(contacts.dialog).toHaveCount(0);
      await expect(shell.toast("Saved Meera Rao.")).toBeVisible();
      await expect(contacts.change("Meera Rao")).toBeFocused();

      const question = clientPage.confirmation("Delete Meera Rao?");
      await press("Tab");
      await expect(contacts.delete("Meera Rao")).toBeFocused();
      await press("Enter");
      await expect(question.getByRole("button", { name: "Keep the contact" })).toBeFocused();
      await press("Enter");
      await expect(question).toHaveCount(0);
      await expect(contacts.delete("Meera Rao")).toBeFocused();
      await press("Enter");
      await expect(question.getByRole("button", { name: "Keep the contact" })).toBeFocused();
      await press("Tab");
      await expect(question.getByRole("button", { name: "Delete", exact: true })).toBeFocused();
      await press("Enter");
      await expect(shell.toast("Deleted Meera Rao.")).toBeVisible();
      await expect(contacts.empty).toBeVisible();
      await expect(contacts.heading).toBeFocused();
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("leaves the next contact's form alone when a deletion answers while it is filled in", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const contacts = new ClientContacts(page);
    const prefix = uniquePrefix("contacts");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      await addContact(api, client.id, { name: "Meera Shah", phoneNumber: "+91 98200 12345" });
      await clientPage.goto(client.id);

      const release = await holdServerFunctionCalls(page, clientPath(client.id));
      await contacts.delete("Meera Shah").click();
      await clientPage.answer("Delete Meera Shah?", "Delete");
      await expect(contacts.delete("Meera Shah")).toHaveAttribute("aria-busy", "true");
      await contacts.addButton.click();
      await expect(contacts.name).toBeFocused();
      await page.keyboard.type("Vikram I");
      release();

      await expect(shell.toast("Deleted Meera Shah.")).toBeVisible();
      await expect(contacts.names).toHaveCount(0);
      await expect(contacts.name).toBeFocused();
      await page.keyboard.type("yer");
      await expect(contacts.name).toHaveValue("Vikram Iyer");
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("keeps a long name without a break inside its card, the question and the refusal", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const contacts = new ClientContacts(page);
    const prefix = uniquePrefix("contacts");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      await addContact(api, client.id, { name: nameWithoutABreak, workEmail: nameWithoutABreak });
      await clientPage.goto(client.id);
      await expect(contacts.names).toHaveText([nameWithoutABreak]);
      await expectNothingWiderThan(contacts.card);

      await contacts.delete(nameWithoutABreak).click();
      const question = clientPage.confirmation(`Delete ${nameWithoutABreak}?`);
      await expect(question).toBeVisible();
      await expectNothingWiderThan(question);
      await clientPage.answer(`Delete ${nameWithoutABreak}?`, "Keep the contact");

      await contacts.addButton.click();
      await contacts.name.fill("Meera Shah");
      await contacts.workEmail.fill(nameWithoutABreak);
      await contacts.save.click();
      await expect(contacts.summary).toContainText(
        `The contact ${nameWithoutABreak} of this client already has this email.`,
      );
      await expectNothingWiderThan(contacts.dialog);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("says that the client or the contact no longer exists when someone else deleted it", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const contacts = new ClientContacts(page);
    const prefix = uniquePrefix("contacts");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const meera = await addContact(api, client.id, { name: "Meera Shah", phoneNumber: "+91 98200 12345" });
      await clientPage.goto(client.id);

      await contacts.change("Meera Shah").click();
      expect((await api.delete(contactApi(client.id, meera.id))).status(), "the contact deleted").toBe(204);
      await contacts.save.click();
      await expect(contacts.summary).toContainText("This contact no longer exists.");
      await contacts.cancel.click();

      expect((await api.delete(clientApi(client.id))).status(), "the client deleted").toBe(204);
      await contacts.delete("Meera Shah").click();
      await clientPage.answer("Delete Meera Shah?", "Delete");
      await expect(contacts.refusal("Meera Shah")).toContainText("This client no longer exists.");
      await contacts.addButton.click();
      await contacts.name.fill("Vikram Iyer");
      await contacts.phoneNumber.fill("+91 98200 54321");
      await contacts.save.click();
      await expect(contacts.summary).toContainText("This client no longer exists.");
    } finally {
      await removeClients(api, prefix);
    }
  });
});
