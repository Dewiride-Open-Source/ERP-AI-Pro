import type { Locator } from "@playwright/test";

import { dayInIndia } from "../../../fixtures/dates";
import { png } from "../../../fixtures/files";
import { addClient, registeredClient, removeClients } from "../../../fixtures/records/client-records";
import {
  addEngagement,
  addEngagementFile,
  engagementApi,
  engagementFilesApi,
  fixedPriceContract,
  ownRecordId,
  readEngagementFiles,
  readEngagements,
} from "../../../fixtures/records/engagement-records";
import {
  deactivatePersonRecord,
  registerPersonRecord,
  removeRecords,
  uniquePrefix,
} from "../../../fixtures/records/person-records";
import { expect, tabOntoLink, test, themes } from "../../../fixtures/test";
import { ClientEngagements } from "../../../pages/clients/core/client-engagements.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import { EditEngagementPage } from "../../../pages/clients/core/engagement-form.page";
import { EngagementPage, engagementPath } from "../../../pages/clients/core/engagement.page";
import { typedDate } from "../../../pages/identity/users/person.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";
import { searchedListAddress } from "../../../pages/shared/lists/searched-list.page";

const nameWithoutABreak = "MaintenanceOfTheWarehouseManagementSystemAndItsHandheldScannersAcrossAllSites2027";

const recordGone = "The record does not exist, or you may not see its files.";

async function expectNothingWiderThan(box: Locator): Promise<void> {
  expect(
    await box.evaluate((element) => element.scrollWidth - element.clientWidth),
    `how far the text runs out of ${box.toString()}`,
  ).toBeLessThanOrEqual(0);
}

test.describe("the page of the contracts with a client", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("shows what was agreed, and says when the person responsible can no longer sign in", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const clientName = `${prefix} Private Limited`;
        const asha = `${prefix} Asha`;
        const [firstDay, lastDay] = [dayInIndia(-30), dayInIndia(60)];
        const people: string[] = [];
        try {
          const client = await addClient(api, registeredClient(clientName));
          const responsible = await registerPersonRecord(api, {
            displayName: asha,
            workEmail: `${prefix}@example.com`,
            dateOfJoining: dayInIndia(-400),
          });
          people.push(responsible.id);
          const { id } = await addEngagement(
            api,
            client.id,
            fixedPriceContract("Website rebuild", responsible.id, {
              startsOn: firstDay,
              endsOn: lastDay,
              amount: 1_250_000.5,
              orderNumber: "PO/2026/17",
              orderDate: firstDay,
              reminderDays: 0,
            }),
          );

          await contractPage.goto(client.id, id);
          await expect(page).toHaveTitle("Website rebuild · ERP-AI-Pro");
          await expect(contractPage.heading).toHaveText("Website rebuild");
          await expect(contractPage.state).toHaveText("Running");
          await expect(contractPage.client).toHaveText(clientName);
          await expect(contractPage.details).toMatchAriaSnapshot(`
            - heading "The contract" [level=2]
            - term: Starts on
            - definition: ${typedDate(firstDay)}
            - term: Ends on
            - definition: ${typedDate(lastDay)}
            - term: Billed by
            - definition: A fixed price
            - term: Price
            - definition: ₹12,50,000.50
            - term: Client's order number
            - definition: PO/2026/17
            - term: Date of the order
            - definition: ${typedDate(firstDay)}
            - heading "Who looks after it" [level=2]
            - term: Person responsible
            - definition: ${asha}
            - term: Email before the end
            - definition: On the last day
          `);
          await expect(contractPage.amounts).toHaveCount(0);
          await capture("engagement-fixed-price");

          await deactivatePersonRecord(api, responsible);
          await contractPage.goto(client.id, id);
          await expect(contractPage.responsibleInactive).toHaveText(
            "Cannot sign in to the ERP, so every administrator gets the email before the end. Choose somebody else with Edit details.",
          );
          await capture("engagement-person-inactive", contractPage.details);
        } finally {
          await removeClients(api, prefix);
          await removeRecords(api, { people });
        }
      });

      test("keeps the files of the signed agreement, each change of them in the history of the contract", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const contractPage = new EngagementPage(page);
        const { files } = contractPage;
        const prefix = uniquePrefix("contract");
        const agreement = png({ name: "agreement.png" });
        const by = person?.name ?? "";
        try {
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
          const { id } = await addEngagement(
            api,
            client.id,
            fixedPriceContract("Website rebuild", await ownRecordId(api)),
          );

          await contractPage.goto(client.id, id);
          await expect(files.heading).toBeVisible();
          await expect(files.empty).toMatchAriaSnapshot(`
            - text: No files are stored here yet. Add the first one above.
          `);
          await files.add({
            name: "agreement.exe",
            mimeType: "application/x-msdownload",
            buffer: Buffer.from("MZ"),
          });
          await expect(files.refusal).toHaveText("agreement.exe: files of this type cannot be uploaded.");

          await files.add(agreement);
          await expect(files.announcement).toHaveText("agreement.png was uploaded.");
          await expect(files.names).toHaveText(["agreement.png"]);
          await files.add(png({ name: "annexure.png" }));
          await expect(files.announcement).toHaveText("annexure.png was uploaded.");
          await expect(files.names).toHaveCount(2);
          await expect(files.file("agreement.png")).toContainText(/PNG image · 256 bytes · added /);
          await expect(contractPage.changes.first()).toHaveText(
            `${by} uploaded the file annexure.png of Website rebuild.`,
          );
          await capture("engagement-files");

          const downloaded = await files.download("agreement.png");
          expect(downloaded.name).toBe("agreement.png");
          expect(downloaded.content.equals(agreement.buffer), "the content of the stored file").toBe(true);

          await files.deleteButton("agreement.png").click();
          await expect(contractPage.confirmation("Delete agreement.png?")).toContainText(
            "The file leaves this page for good, and the links that download it stop working.",
          );
          await capture("engagement-file-delete", contractPage.confirmation("Delete agreement.png?"));
          await contractPage.answer("Delete agreement.png?", "Keep the file");
          await expect(files.deleteButton("agreement.png")).toBeFocused();
          await files.deleteButton("agreement.png").click();
          await contractPage.answer("Delete agreement.png?", "Delete");
          await expect(shell.toast("Deleted agreement.png.")).toBeVisible();
          await expect(files.names).toHaveText(["annexure.png"]);
          await expect(files.heading, "the deleted file's button is gone").toBeFocused();
          await expect(contractPage.changes.first()).toHaveText(
            `${by} deleted the file agreement.png of Website rebuild.`,
          );
          expect(await readEngagementFiles(api, id)).toEqual(["annexure.png"]);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("deletes a contract after asking, and counts one deleted elsewhere as deleted", async ({
    page,
    api,
    capture,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const contracts = new ClientEngagements(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const own = await ownRecordId(api);
      await addEngagement(api, client.id, fixedPriceContract("Website rebuild", own));
      const ended = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Yearly audit", own, { startsOn: dayInIndia(-90), endsOn: dayInIndia(-1) }),
      );

      await page.goto(searchedListAddress(clientPath(client.id), { q: "website" }));
      await clientPage.waitUntilInteractive();
      await contracts.nameLink("Website rebuild").click();
      await expect(contractPage.heading).toHaveText("Website rebuild");
      await contractPage.waitUntilInteractive();
      await contractPage.deleteAction.click();
      await expect(contractPage.confirmation("Delete Website rebuild?")).toContainText(
        "Delete a contract that was added by mistake; it leaves the client's page for good, with its amounts and files. When the contract is over, give it a last day instead.",
      );
      await capture("engagement-delete", contractPage.confirmation("Delete Website rebuild?"));
      await contractPage.answer("Delete Website rebuild?", "Keep the contract");
      await expect(contractPage.deleteAction).toBeFocused();
      expect(await readEngagements(api, client.id), "the contract kept").toHaveLength(2);

      await contractPage.deleteAction.click();
      await contractPage.answer("Delete Website rebuild?", "Delete");
      await expect(shell.toast("Deleted Website rebuild.")).toBeVisible();
      await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
      await clientPage.waitUntilInteractive();
      expect(await contracts.list.titles()).toEqual(["Yearly audit"]);
      await page.goBack();
      await expect(contracts.list.noMatches, "the search the person came from").toBeVisible();
      await shell.waitUntilLoaded();

      await contractPage.goto(client.id, ended.id);
      await expect(contractPage.state).toHaveText("Ended");
      expect((await api.delete(engagementApi(client.id, ended.id))).status(), "deleted elsewhere").toBe(204);
      await contractPage.deleteAction.click();
      await expect(contractPage.confirmation("Delete Yearly audit?")).not.toContainText("give it a last day");
      await contractPage.answer("Delete Yearly audit?", "Delete");
      await expect(shell.toast("Yearly audit is not in the list any more.")).toContainText(
        "It had already been deleted.",
      );
      await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
      await expect(contracts.empty).toBeVisible();
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("answers that a page does not exist for a contract that was deleted, and for the contract of another client", async ({
    page,
    api,
  }) => {
    test.slow();
    const prefix = uniquePrefix("contract");
    try {
      const own = await ownRecordId(api);
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const other = await addClient(api, registeredClient(`${prefix} Other`));
      const kept = await addEngagement(api, client.id, fixedPriceContract("Website rebuild", own));
      const deleted = await addEngagement(api, client.id, fixedPriceContract("Yearly audit", own));
      expect((await api.delete(engagementApi(client.id, deleted.id))).status(), "the deletion").toBe(204);

      for (const path of [engagementPath(client.id, deleted.id), engagementPath(other.id, kept.id)]) {
        for (const address of [path, `${path}/edit`]) {
          const response = await page.request.get(address);
          expect(response.status(), address).toBe(404);
        }
      }
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("changes the files and deletes the contract with the keyboard alone", async ({ page, api }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const editPage = new EditEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const { files } = contractPage;
    const prefix = uniquePrefix("contract");
    const press = (key: string) => page.keyboard.press(key);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const { id } = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );
      // Added together with the key press, the listener can come too late for the dialog.
      page.on("filechooser", (chooser) => void chooser.setFiles(png({ name: "agreement.png" })));
      await contractPage.goto(client.id, id);

      await expect(files.chooseFile).toBeEnabled();
      await files.chooseFile.focus();
      await press("Enter");
      await expect(files.names).toHaveText(["agreement.png"]);
      await expect(files.chooseFile).toBeEnabled();
      await files.chooseFile.focus();
      await press("Tab");
      await expect(files.downloadButton("agreement.png")).toBeFocused();
      await press("Tab");
      await expect(files.deleteButton("agreement.png")).toBeFocused();
      const aboutTheFile = contractPage.confirmation("Delete agreement.png?");
      await press("Enter");
      await expect(aboutTheFile.getByRole("button", { name: "Keep the file" })).toBeFocused();
      await press("Tab");
      await expect(aboutTheFile.getByRole("button", { name: "Delete", exact: true })).toBeFocused();
      await press("Enter");
      await expect(shell.toast("Deleted agreement.png.")).toBeVisible();
      await expect(files.heading).toBeFocused();

      await tabOntoLink(page, contractPage.edit);
      await press("Enter");
      await expect(editPage.heading).toHaveText("Edit Website rebuild");
      await page.goBack();
      await expect(contractPage.heading).toHaveText("Website rebuild");
      await contractPage.waitUntilInteractive();

      const question = contractPage.confirmation("Delete Website rebuild?");
      await contractPage.deleteAction.focus();
      await press("Enter");
      await expect(question.getByRole("button", { name: "Keep the contract" })).toBeFocused();
      await press("Escape");
      await expect(question).toHaveCount(0);
      await expect(contractPage.deleteAction).toBeFocused();
      await press("Enter");
      await expect(question.getByRole("button", { name: "Keep the contract" })).toBeFocused();
      await press("Tab");
      await press("Enter");
      await expect(shell.toast("Deleted Website rebuild.")).toBeVisible();
      await expect(clientPage.heading).toHaveText(`${prefix} Private Limited`);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("keeps long names without a break inside the page, the list and the questions", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const contracts = new ClientEngagements(page);
    const contractPage = new EngagementPage(page);
    const { files } = contractPage;
    const prefix = uniquePrefix("contract");
    const fileName = `${nameWithoutABreak}.png`;
    const people: string[] = [];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const responsible = await registerPersonRecord(api, {
        displayName: nameWithoutABreak,
        workEmail: `${prefix}@example.com`,
      });
      people.push(responsible.id);
      const { id } = await addEngagement(api, client.id, {
        name: nameWithoutABreak,
        startsOn: dayInIndia(-30),
        billing: "milestones",
        milestones: [{ name: nameWithoutABreak, amount: 999_999_999_999.99, expectedOn: dayInIndia(30) }],
        responsibleId: responsible.id,
      });
      await addEngagementFile(api, id, png({ name: fileName }));

      await contractPage.goto(client.id, id);
      await expect(files.names).toHaveText([fileName]);
      const cards = contractPage.details.locator("[data-slot='card']");
      await expect(cards).toHaveCount(3);
      for (const box of [
        page.locator("html"),
        ...(await cards.all()),
        contractPage.amounts.locator("[data-slot='table-container']"),
        files.card,
        contractPage.history,
      ]) {
        await expectNothingWiderThan(box);
      }
      for (const [button, title, keep] of [
        [files.deleteButton(fileName), `Delete ${fileName}?`, "Keep the file"],
        [contractPage.deleteAction, `Delete ${nameWithoutABreak}?`, "Keep the contract"],
      ] as const) {
        await button.click();
        await expect(contractPage.confirmation(title)).toBeVisible();
        await expectNothingWiderThan(contractPage.confirmation(title));
        await contractPage.answer(title, keep);
      }

      await clientPage.goto(client.id);
      await expect(contracts.nameLink(nameWithoutABreak)).toBeVisible();
      await expectNothingWiderThan(page.locator("html"));
      await expectNothingWiderThan(contracts.card);
    } finally {
      await removeClients(api, prefix);
      await removeRecords(api, { people });
    }
  });

  test.describe("with a file or contract someone else deleted", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 404/ });

    test("says that a file is gone when someone else deleted it, or deleted the contract", async ({
      page,
      api,
    }) => {
      test.slow();
      const shell = new AppShell(page);
      const contractPage = new EngagementPage(page);
      const { files } = contractPage;
      const prefix = uniquePrefix("contract");
      try {
        const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
        const { id } = await addEngagement(
          api,
          client.id,
          fixedPriceContract("Website rebuild", await ownRecordId(api)),
        );
        const gone = await addEngagementFile(api, id, png({ name: "gone.png" }));
        await addEngagementFile(api, id, png({ name: "agreement.png" }));
        await contractPage.goto(client.id, id);

        expect((await api.delete(`${engagementFilesApi(id)}/${gone}`)).status(), "deleted elsewhere").toBe(
          204,
        );
        await files.downloadButton("gone.png").click();
        await expect(files.error("gone.png")).toHaveText(
          "The attachment does not exist, or the link to it is not valid.",
        );
        await files.deleteButton("gone.png").click();
        await contractPage.answer("Delete gone.png?", "Delete");
        await expect(shell.toast("gone.png is no longer stored.")).toContainText(
          "It had already been deleted.",
        );
        await expect(files.names).toHaveText(["agreement.png"]);

        expect((await api.delete(engagementApi(client.id, id))).status(), "the contract deleted").toBe(204);
        await files.deleteButton("agreement.png").click();
        await contractPage.answer("Delete agreement.png?", "Delete");
        await expect(files.error("agreement.png")).toHaveText(recordGone);
        await files.add(png({ name: "late.png" }));
        await expect(files.refusal).toHaveText(`late.png: ${recordGone}`);
      } finally {
        await removeClients(api, prefix);
      }
    });
  });
});
