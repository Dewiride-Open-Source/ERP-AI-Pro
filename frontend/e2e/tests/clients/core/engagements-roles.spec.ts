import { randomUUID } from "node:crypto";

import { dayInIndia } from "../../../fixtures/dates";
import { png } from "../../../fixtures/files";
import { addClient, registeredClient, removeClients } from "../../../fixtures/records/client-records";
import {
  addEngagement,
  addEngagementFile,
  engagementApi,
  engagementFilesApi,
  engagementsApi,
  fixedPriceContract,
  ownRecordId,
  readEngagement,
  readEngagementFiles,
  readEngagements,
} from "../../../fixtures/records/engagement-records";
import {
  assignRoles,
  createDesignationRecord,
  removeRecords,
  uniquePrefix,
} from "../../../fixtures/records/person-records";
import { signIn } from "../../../fixtures/sign-in";
import { expect, forEachTheme, signedInApi, test, themes } from "../../../fixtures/test";
import { ClientEngagements } from "../../../pages/clients/core/client-engagements.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import {
  EditEngagementPage,
  editEngagementPath,
  NewEngagementPage,
  newEngagementPath,
} from "../../../pages/clients/core/engagement-form.page";
import { EngagementPage, engagementPath } from "../../../pages/clients/core/engagement.page";
import { typedDate } from "../../../pages/identity/users/person.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const noAccess = "You do not have access to this page";

const notPermitted = "You do not have permission to do this.";

const filesOnlyToSee = "You may see the files of this record, but not add or remove them.";

test.describe("the contracts with a client, for a finance person", () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("adds it with its agreement, changes and deletes it, without the audit trail", async ({
        page,
        api,
        person,
        request,
        browser,
        baseURL,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contracts = new ClientEngagements(page);
        const newPage = new NewEngagementPage(page);
        const editPage = new EditEngagementPage(page);
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const developer = `${prefix} Developer`;
        const today = typedDate(dayInIndia());
        const designations: string[] = [];
        const administration = await browser.newContext({
          ...(baseURL !== undefined && { baseURL }),
          ignoreHTTPSErrors: true,
        });
        const administrator = signedInApi(administration);
        await assignRoles(request, person, ["finance"]);
        try {
          await signIn(administration.request, "administrator");
          designations.push((await createDesignationRecord(administrator, developer)).id);
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));

          await clientPage.goto(client.id);
          await contracts.addLink.click();
          await expect(newPage.save).toBeEnabled();
          await expect(newPage.responsible).toHaveValue(person?.name ?? "");
          await newPage.name.fill("Website care");
          await newPage.startsOn.fill(today);
          await newPage.choose(newPage.rate(1).designation, developer);
          await newPage.rate(1).rate.fill("1500");
          await newPage.files.choose(png({ name: "agreement.png" }));
          await newPage.save.click();
          await expect(shell.toast("Added Website care.")).toBeVisible();
          await expect(contractPage.heading).toHaveText("Website care");
          await contractPage.waitUntilInteractive();
          await expect(contractPage.files.names).toHaveText(["agreement.png"]);
          await expect(contractPage.historyOrItsLoading, "the audit trail is an administrator's").toHaveCount(
            0,
          );
          await capture("engagement-finance");

          await contractPage.edit.click();
          await expect(editPage.save).toBeEnabled();
          await editPage.rate(1).rate.fill("1800");
          await editPage.save.click();
          await expect(shell.toast("Saved the details of Website care.")).toBeVisible();
          await contractPage.waitUntilInteractive();
          expect(await contractPage.rates()).toEqual([
            { Designation: developer, Rate: "₹1,800.00 per hour", From: today },
          ]);

          await contractPage.deleteAction.click();
          await contractPage.answer("Delete Website care?", "Delete");
          await expect(shell.toast("Deleted Website care.")).toBeVisible();
          await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
          await expect(contracts.empty).toBeVisible();
        } finally {
          await removeClients(api, prefix);
          await removeRecords(administrator, { designations });
          await administration.close();
        }
      });
    });
  }

  test("is refused by the add and edit forms opened before the role was taken away", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const newPage = new NewEngagementPage(page);
    const editPage = new EditEngagementPage(page);
    const prefix = uniquePrefix("contract");
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const kept = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );

      await newPage.goto(client.id);
      await newPage.name.fill("Never added");
      await newPage.startsOn.fill(typedDate(dayInIndia()));
      await newPage.billingChoice("A fixed price").click();
      await newPage.price.fill("150000");
      await newPage.files.choose(png({ name: "agreement.png" }));
      await assignRoles(request, person, ["manager"]);
      await newPage.save.click();
      await expect(newPage.summary).toContainText(notPermitted);
      await expect(newPage.files.count, "the chosen file stays with the form").toHaveText(
        "1 file is chosen.",
      );

      await assignRoles(request, person, ["finance"]);
      await editPage.goto(client.id, kept.id);
      await editPage.name.fill("Never changed");
      await assignRoles(request, person, ["manager"]);
      await editPage.save.click();
      await expect(editPage.summary).toContainText(notPermitted);

      expect(
        (await readEngagements(api, client.id)).map(({ name }) => name),
        "the contract after both refusals",
      ).toEqual(["Website rebuild"]);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });

  test.describe("whose role was taken away while the page is open", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 403/ });

    test("is refused the deletion and every change of the files, and may still download one", async ({
      page,
      api,
      person,
      request,
    }) => {
      test.slow();
      const contractPage = new EngagementPage(page);
      const { files } = contractPage;
      const prefix = uniquePrefix("contract");
      await assignRoles(request, person, ["finance"]);
      try {
        const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
        const { id } = await addEngagement(
          api,
          client.id,
          fixedPriceContract("Website rebuild", await ownRecordId(api)),
        );
        await addEngagementFile(api, id, png({ name: "agreement.png" }));
        await contractPage.goto(client.id, id);
        await assignRoles(request, person, ["manager"]);

        await contractPage.deleteAction.click();
        await contractPage.answer("Delete Website rebuild?", "Delete");
        await expect(contractPage.deleteError).toHaveText(notPermitted);
        await files.add(png({ name: "annexure.png" }));
        await expect(files.refusal).toContainText(`annexure.png: ${filesOnlyToSee}`);
        await files.deleteButton("agreement.png").click();
        await contractPage.answer("Delete agreement.png?", "Delete");
        await expect(files.error("agreement.png")).toHaveText(filesOnlyToSee);
        const downloaded = await files.download("agreement.png");
        expect(downloaded.name).toBe("agreement.png");

        expect(await readEngagementFiles(api, id), "the files after the refusals").toEqual(["agreement.png"]);
      } finally {
        await assignRoles(request, person, ["finance"]);
        await removeClients(api, prefix);
      }
    });
  });
});

test.describe("the contracts with a client, for a manager", () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("sees the contract, its amounts and its files, and can change none of them", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contracts = new ClientEngagements(page);
        const contractPage = new EngagementPage(page);
        const { files } = contractPage;
        const prefix = uniquePrefix("contract");
        const agreement = png({ name: "agreement.png" });
        const [designDay, releaseDay] = [dayInIndia(20), dayInIndia(80)];
        await assignRoles(request, person, ["finance"]);
        try {
          const own = await ownRecordId(api);
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
          const without = await addClient(api, registeredClient(`${prefix} Without contracts`));
          const agreed = await addEngagement(api, client.id, {
            name: "Mobile app",
            startsOn: dayInIndia(-5),
            endsOn: dayInIndia(90),
            billing: "milestones",
            milestones: [
              { name: "Design", amount: 100_000, expectedOn: designDay },
              { name: "Release", amount: 200_000.3, expectedOn: releaseDay },
            ],
            responsibleId: own,
            reminderDays: 30,
          });
          const bare = await addEngagement(api, client.id, fixedPriceContract("Yearly audit", own));
          const file = await addEngagementFile(api, agreed.id, agreement);
          await assignRoles(request, person, ["manager"]);

          await clientPage.goto(client.id);
          await expect(contracts.list.status).toHaveText("Showing all 2 contracts.");
          await expect(contracts.addLink).toHaveCount(0);
          await capture("client-engagements-manager", contracts.card);
          await contracts.nameLink("Mobile app").click();
          await expect(contractPage.heading).toHaveText("Mobile app");
          await contractPage.waitUntilInteractive();
          expect(await contractPage.milestones()).toEqual([
            { Milestone: "Design", Amount: "₹1,00,000.00", "Expected on": typedDate(designDay) },
            { Milestone: "Release", Amount: "₹2,00,000.30", "Expected on": typedDate(releaseDay) },
          ]);
          await expect(contractPage.actions).toHaveCount(0);
          await expect(contractPage.historyOrItsLoading).toHaveCount(0);
          await expect(files.names).toHaveText(["agreement.png"]);
          await expect(files.dropZone).toHaveCount(0);
          await expect(files.deleteButton("agreement.png")).toHaveCount(0);
          const downloaded = await files.download("agreement.png");
          expect(downloaded.content.equals(agreement.buffer), "the downloaded file").toBe(true);
          await capture("engagement-manager");

          await contractPage.goto(client.id, bare.id);
          await expect(files.empty).toHaveText("No files are stored here yet.");
          await clientPage.goto(without.id);
          await expect(contracts.empty).toHaveText("No contracts are recorded yet.");

          for (const path of [newEngagementPath(client.id), editEngagementPath(client.id, agreed.id)]) {
            await page.goto(path);
            await expect(page.getByRole("heading", { name: noAccess, level: 1 }), path).toBeVisible();
            await expect(page, path).toHaveTitle("No access · ERP-AI-Pro");
            await shell.waitUntilInteractive();
          }

          const answers = [
            {
              request: "an addition",
              response: await api.post(engagementsApi(client.id), {
                headers: { "Idempotency-Key": randomUUID() },
                data: fixedPriceContract("Refused", own),
              }),
            },
            {
              request: "a change",
              response: await api.put(engagementApi(client.id, agreed.id), {
                data: { ...fixedPriceContract("Refused", own), version: agreed.version },
              }),
            },
            { request: "a deletion", response: await api.delete(engagementApi(client.id, agreed.id)) },
            {
              request: "a new file",
              response: await api.post(engagementFilesApi(agreed.id), { multipart: { file: agreement } }),
            },
            {
              request: "the deletion of a file",
              response: await api.delete(`${engagementFilesApi(agreed.id)}/${file}`),
            },
          ];
          for (const { request: asked, response } of answers) {
            expect(response.status(), asked).toBe(403);
            expect(await response.json(), asked).toMatchObject({ code: "request.forbidden" });
          }
          expect(await readEngagement(api, client.id, agreed.id), "the contract after the refusals").toEqual(
            agreed,
          );
          expect(await readEngagementFiles(api, agreed.id)).toEqual(["agreement.png"]);
        } finally {
          await assignRoles(request, person, ["finance"]);
          await removeClients(api, prefix);
        }
      });
    });
  }
});

test.describe("the contracts with a client, for an employee", () => {
  forEachTheme("tells them they have no access to its pages", async ({ page }) => {
    const shell = new AppShell(page);
    const [clientId, id] = [randomUUID(), randomUUID()];
    for (const path of [
      newEngagementPath(clientId),
      engagementPath(clientId, id),
      editEngagementPath(clientId, id),
    ]) {
      await page.goto(path);

      await expect(page.getByRole("heading", { name: noAccess, level: 1 }), path).toBeVisible();
      await expect(page, path).toHaveTitle("No access · ERP-AI-Pro");
      await shell.waitUntilInteractive();
    }
  });

  test("the API refuses them the contract, and tells them nothing about its files", async ({
    api,
    person,
    request,
  }) => {
    const prefix = uniquePrefix("contract");
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const { id } = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );
      const file = await addEngagementFile(api, id, png({ name: "agreement.png" }));
      await assignRoles(request, person, []);

      for (const path of [engagementsApi(client.id), engagementApi(client.id, id)]) {
        const response = await api.get(path);
        expect(response.status(), path).toBe(403);
        expect(await response.json(), path).toMatchObject({ code: "request.forbidden" });
      }
      const answers = [
        { request: "the files", response: await api.get(engagementFilesApi(id)) },
        {
          request: "a download",
          response: await api.post(`${engagementFilesApi(id)}/${file}/download-links`),
        },
        { request: "a deletion", response: await api.delete(`${engagementFilesApi(id)}/${file}`) },
        {
          request: "a new file",
          response: await api.post(engagementFilesApi(id), {
            multipart: { file: png({ name: "late.png" }) },
          }),
        },
      ];
      for (const { request: asked, response } of answers) {
        expect(response.status(), asked).toBe(404);
        expect(await response.json(), asked).toMatchObject({ code: "attachment.record-not-found" });
      }
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });
});
