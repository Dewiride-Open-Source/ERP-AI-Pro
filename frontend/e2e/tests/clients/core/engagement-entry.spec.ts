import type { Locator, Page } from "@playwright/test";

import { dayInIndia } from "../../../fixtures/dates";
import { holdUploads, png } from "../../../fixtures/files";
import {
  addClient,
  clientApi,
  overseasClient,
  registeredClient,
  removeClients,
} from "../../../fixtures/records/client-records";
import {
  addEngagement,
  changeEngagement,
  engagementApi,
  fixedPriceContract,
  ownRecordId,
  readEngagement,
  readEngagementFiles,
  readEngagements,
} from "../../../fixtures/records/engagement-records";
import {
  createDesignationRecord,
  deactivatePersonRecord,
  designationsApi,
  registerPersonRecord,
  removeRecords,
  uniquePrefix,
} from "../../../fixtures/records/person-records";
import { expect, pressArrowUntilChecked, tabOntoLink, test, themes } from "../../../fixtures/test";
import { ClientEngagements } from "../../../pages/clients/core/client-engagements.page";
import { isSaveRequest } from "../../../pages/clients/core/client-form.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import {
  EditEngagementPage,
  editEngagementPath,
  type EngagementForm,
  NewEngagementPage,
  newEngagementPath,
} from "../../../pages/clients/core/engagement-form.page";
import { EngagementPage, engagementPath } from "../../../pages/clients/core/engagement.page";
import { typedDate } from "../../../pages/identity/users/person.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";
import { searchedListAddress } from "../../../pages/shared/lists/searched-list.page";

const addedContractPath = /^\/clients\/core\/clients\/[0-9a-f-]{36}\/engagements\/([0-9a-f-]{36})$/;

function watchSaves(page: Page, pathname: string): { count: () => number } {
  let count = 0;
  page.on("request", (request) => {
    if (isSaveRequest(request, pathname)) count += 1;
  });
  return { count: () => count };
}

async function expectRefused(form: EngagementForm, box: Locator, message: string): Promise<void> {
  await expect(box, message).toHaveAttribute("aria-invalid", "true");
  await expect(form.fieldOf(box)).toContainText(message);
}

test.describe("adding and changing the contracts with a client", () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("adds a contract billed by the time worked, with its rates, its order and the signed agreement", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contracts = new ClientEngagements(page);
        const newPage = new NewEngagementPage(page);
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const clientName = `${prefix} Private Limited`;
        const [developer, architect, asha] = [`${prefix} Developer`, `${prefix} Architect`, `${prefix} Asha`];
        const [firstDay, secondRateDay, lastDay] = [dayInIndia(-10), dayInIndia(20), dayInIndia(80)];
        const designations: string[] = [];
        const people: string[] = [];
        try {
          const client = await addClient(api, registeredClient(clientName));
          const saves = watchSaves(page, newEngagementPath(client.id));
          for (const name of [developer, architect]) {
            designations.push((await createDesignationRecord(api, name)).id);
          }
          people.push(
            (
              await registerPersonRecord(api, {
                displayName: asha,
                workEmail: `${prefix}@example.com`,
                dateOfJoining: dayInIndia(-400),
              })
            ).id,
          );

          await clientPage.goto(client.id);
          await contracts.addLink.click();
          await expect(newPage.heading).toHaveText(`Add a contract for ${clientName}`);
          await expect(newPage.save).toBeEnabled();
          await expect(page).toHaveTitle("Add a contract · ERP-AI-Pro");
          await expect(newPage.form).toMatchAriaSnapshot(`
            - form "Add a contract for ${clientName}":
              - group "The contract":
                - heading "The contract" [level=2]
              - group "How it is billed":
                - heading "How it is billed" [level=2]
                - text: Amounts are in rupees.
              - group "Order and agreement":
                - heading "Order and agreement" [level=2]
              - group "Who looks after it":
                - heading "Who looks after it" [level=2]
              - button "Add the contract"
              - link "Cancel":
                - /url: ${clientPath(client.id)}
          `);
          await expect(newPage.billingChoice("Time worked")).toBeChecked();
          await expect(newPage.rates).toHaveCount(1);
          await expect(newPage.rate(1).remove, "the only rate has nothing to remove").toHaveCount(0);
          await expect(newPage.responsible).toHaveValue(person?.name ?? "");
          await expect(newPage.reminderDays).toHaveValue("30");
          await capture("new-engagement");

          await newPage.save.click();
          await expect(newPage.name).toBeFocused();
          for (const [box, message] of [
            [newPage.name, "Enter a name for the contract."],
            [newPage.startsOn, "Enter the first day of the contract."],
            [newPage.rate(1).designation, "Choose the designation."],
            [newPage.rate(1).rate, "Enter the rate."],
          ] as const) {
            await expect(box, message).toHaveAttribute("aria-invalid", "true");
            await expect(newPage.fieldOf(box)).toContainText(message);
          }
          expect(saves.count(), "Server Function calls").toBe(0);
          await capture("new-engagement-refused-in-the-browser");

          await newPage.name.fill("Website rebuild");
          await newPage.startsOn.fill(typedDate(firstDay));
          await newPage.endsOn.fill(typedDate(lastDay));
          await newPage.choose(newPage.rate(1).designation, developer);
          await newPage.rate(1).rate.fill("1500");

          await newPage.addRate.click();
          const second = newPage.rate(2);
          await expect(second.designation).toBeFocused();
          await expect(second.per, "a new rate is per what the one before it is").toHaveText("Hour");
          await newPage.choose(second.designation, developer);
          await newPage.choose(second.designation, architect);
          await second.rate.fill("12000.50");
          await newPage.choosePer(second, "Day");
          await second.from.fill(typedDate(secondRateDay));

          await newPage.orderNumber.fill("PO/2026/17");
          await newPage.orderDate.fill(typedDate(firstDay));
          await newPage.files.choose(png({ name: "agreement.png" }));
          await newPage.files.choose(png({ name: "annexure.png" }));
          await expect(newPage.files.count).toHaveText("2 files are chosen.");
          await newPage.choose(newPage.responsible, asha);
          await newPage.reminderDays.fill("45");
          await capture("new-engagement-filled-in");

          await newPage.save.click();
          await expect(shell.toast("Added Website rebuild.")).toBeVisible();
          await expect(page).toHaveURL((url) => addedContractPath.test(url.pathname));
          const id = addedContractPath.exec(new URL(page.url()).pathname)?.[1] ?? "";
          await expect(contractPage.heading).toHaveText("Website rebuild");
          await expect(page).toHaveTitle("Website rebuild · ERP-AI-Pro");
          await expect(shell.toast("Stored 2 files.")).toBeVisible();
          await expect(contractPage.files.names).toHaveCount(2);
          await contractPage.waitUntilInteractive();
          await expect(contractPage.state).toHaveText("Running");
          expect(await contractPage.rates()).toEqual([
            { Designation: architect, Rate: "₹12,000.50 per day", From: typedDate(secondRateDay) },
            { Designation: developer, Rate: "₹1,500.00 per hour", From: typedDate(firstDay) },
          ]);
          expect([...(await readEngagementFiles(api, id))].sort()).toEqual(["agreement.png", "annexure.png"]);
          await capture("engagement");

          await page.goBack();
          await expect(page, "the form leaves the history once its contract is added").toHaveURL(
            (url) => url.pathname === clientPath(client.id),
          );
          await clientPage.waitUntilInteractive();
          await expect(contracts.nameLink("Website rebuild")).toBeVisible();
          await capture("client-with-a-contract");
        } finally {
          await removeClients(api, prefix);
          await removeRecords(api, { people, designations });
        }
      });

      test("asks each way of billing for its own amounts, in the currency of the client", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const newPage = new NewEngagementPage(page);
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const [designDay, releaseDay] = [dayInIndia(40), dayInIndia(90)];
        try {
          const client = await addClient(api, overseasClient(`${prefix} Abroad`));

          await newPage.goto(client.id);
          await expect(newPage.form).toContainText("Amounts are in USD.");
          const amountsOf = [
            { billing: "Time worked", box: newPage.rates },
            { billing: "A fixed price", box: newPage.price },
            { billing: "An amount a month", box: newPage.amountAMonth },
            { billing: "Milestones", box: newPage.milestones },
          ] as const;
          for (const { billing, box } of amountsOf) {
            await newPage.billingChoice(billing).click();
            await expect(newPage.billingChoice(billing)).toBeChecked();
            for (const other of amountsOf) {
              await expect(other.box, `${other.billing} while billed by ${billing}`).toHaveCount(
                other.box === box ? 1 : 0,
              );
            }
          }

          await newPage.name.fill("Mobile app");
          await newPage.startsOn.fill(typedDate(dayInIndia(5)));
          await newPage.billingChoice("A fixed price").click();
          await newPage.save.click();
          await expect(newPage.price).toBeFocused();
          await expectRefused(newPage, newPage.price, "Enter the price.");
          await newPage.billingChoice("An amount a month").click();
          await expect(newPage.amountAMonth, "the price that was missing").not.toHaveAttribute(
            "aria-invalid",
          );
          await newPage.save.click();
          await expectRefused(newPage, newPage.amountAMonth, "Enter the amount a month.");

          await newPage.billingChoice("Milestones").click();
          await newPage.save.click();
          const first = newPage.milestone(1);
          await expect(first.name).toBeFocused();
          await expectRefused(newPage, first.name, "Enter the milestone's name.");
          await expectRefused(newPage, first.amount, "Enter the milestone's amount.");
          await expectRefused(newPage, first.expectedOn, "Enter the expected date.");
          await capture("new-engagement-milestones-refused");

          await first.name.fill("Design");
          await first.amount.fill("4000.50");
          await first.expectedOn.fill(typedDate(designDay));
          await newPage.addMilestone.click();
          const second = newPage.milestone(2);
          await expect(second.name).toBeFocused();
          await second.name.fill("Release");
          await second.amount.fill("6000");
          await second.expectedOn.fill(typedDate(releaseDay));
          await newPage.save.click();

          await expect(shell.toast("Added Mobile app.")).toBeVisible();
          await expect(contractPage.heading).toHaveText("Mobile app");
          await contractPage.waitUntilInteractive();
          await expect(contractPage.state).toHaveText("Not started");
          await expect(contractPage.detail("Billed by")).toHaveText("Milestones");
          await expect(contractPage.amounts).toContainText("$10,000.50 in all.");
          expect(await contractPage.milestones()).toEqual([
            { Milestone: "Design", Amount: "$4,000.50", "Expected on": typedDate(designDay) },
            { Milestone: "Release", Amount: "$6,000.00", "Expected on": typedDate(releaseDay) },
          ]);
          await expect(contractPage.files.empty).toBeVisible();
          await capture("engagement-milestones");
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("changes the contract and how it is billed, and refuses a change made from an old version", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const contracts = new ClientEngagements(page);
        const editPage = new EditEngagementPage(page);
        const contractPage = new EngagementPage(page);
        const prefix = uniquePrefix("contract");
        const [firstDay, secondRateDay, lastDay] = [dayInIndia(-40), dayInIndia(-5), dayInIndia(60)];
        const designations: string[] = [];
        try {
          const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
          const developer = await createDesignationRecord(api, `${prefix} Developer`);
          designations.push(developer.id);
          const responsibleId = await ownRecordId(api);
          const added = await addEngagement(api, client.id, {
            name: "Website rebuild",
            startsOn: firstDay,
            endsOn: lastDay,
            billing: "timeWorked",
            rates: [
              { designationId: developer.id, unit: "hour", amount: 1500, effectiveFrom: firstDay },
              { designationId: developer.id, unit: "day", amount: 13_000.5, effectiveFrom: secondRateDay },
            ],
            orderNumber: "PO/2026/17",
            orderDate: firstDay,
            responsibleId,
            reminderDays: 15,
          });

          await page.goto(searchedListAddress(clientPath(client.id), { q: "website" }));
          await clientPage.waitUntilInteractive();
          await contracts.nameLink("Website rebuild").click();
          await expect(contractPage.heading).toHaveText("Website rebuild");
          await contractPage.edit.click();
          await expect(page).toHaveURL((url) => url.pathname === editEngagementPath(client.id, added.id));
          await expect(editPage.heading).toHaveText("Edit Website rebuild");
          await expect(page).toHaveTitle("Edit Website rebuild · ERP-AI-Pro");
          await expect(editPage.save).toBeEnabled();
          for (const [box, value] of [
            [editPage.name, "Website rebuild"],
            [editPage.startsOn, typedDate(firstDay)],
            [editPage.endsOn, typedDate(lastDay)],
            [editPage.rate(1).designation, developer.name],
            [editPage.rate(1).rate, "1,500.00"],
            [editPage.rate(1).from, ""],
            [editPage.rate(2).designation, developer.name],
            [editPage.rate(2).rate, "13,000.50"],
            [editPage.rate(2).from, typedDate(secondRateDay)],
            [editPage.orderNumber, "PO/2026/17"],
            [editPage.orderDate, typedDate(firstDay)],
            [editPage.responsible, person?.name ?? ""],
            [editPage.reminderDays, "15"],
          ] as const) {
            await expect(box).toHaveValue(value);
          }
          await expect(editPage.billingChoice("Time worked")).toBeChecked();
          await expect(editPage.rate(1).per).toHaveText("Hour");
          await expect(editPage.rate(2).per).toHaveText("Day");
          await capture("edit-engagement");

          await editPage.name.fill("Website care");
          await editPage.endsOn.fill("");
          await editPage.billingChoice("An amount a month").click();
          await editPage.amountAMonth.fill("75000");
          await editPage.save.click();
          await expect(shell.toast("Saved the details of Website rebuild.")).toBeVisible();
          await expect(page).toHaveURL((url) => url.pathname === engagementPath(client.id, added.id));
          await expect(contractPage.heading).toHaveText("Website care");
          await expect(contractPage.detail("Billed by")).toHaveText("An amount a month");
          await expect(contractPage.detail("Amount")).toHaveText("₹75,000.00 a month");
          await expect(contractPage.detail("Ends on")).toHaveText("No end is agreed");
          await expect(contractPage.detail("Email before the end")).toHaveText(
            "15 days before the last day, once the contract has one",
          );
          await expect(contractPage.amounts, "the rates left with the way of billing").toHaveCount(0);
          await contractPage.waitUntilInteractive();
          await expect(
            contractPage.changes.filter({ hasText: "changed the contract Website care." }),
          ).toHaveCount(1);
          await capture("engagement-changed");

          await page.goBack();
          await expect(page, "the form leaves the history once its contract is saved").toHaveURL(
            (url) => url.pathname === engagementPath(client.id, added.id),
          );
          await expect(contractPage.heading, "the page the change started from").toHaveText("Website care");
          await page.goBack();
          await expect(contracts.nameLink("Website care"), "the list the person came from").toBeVisible();
          await shell.waitUntilLoaded();

          await editPage.goto(client.id, added.id);
          await changeEngagement(
            api,
            client.id,
            await readEngagement(api, client.id, added.id),
            fixedPriceContract("Website support", responsibleId),
          );
          await editPage.reminderDays.fill("20");
          await editPage.save.click();
          await expect(editPage.summary).toBeFocused();
          await expect(editPage.summary).toContainText(
            "Someone else changed this contract after the page was loaded. Reload the page and make your changes again.",
          );
          await capture("edit-engagement-changed-elsewhere");
          expect(
            await readEngagement(api, client.id, added.id),
            "the change made elsewhere kept",
          ).toMatchObject({ name: "Website support", reminderDays: 30 });
        } finally {
          await removeClients(api, prefix);
          await removeRecords(api, { designations });
        }
      });
    });
  }

  test("refuses what does not fit together beside the box it is in, and takes it once it does", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const newPage = new NewEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const [firstDay, laterDay, lastDay] = [dayInIndia(10), dayInIndia(55), dayInIndia(100)];
    const [twoDaysBefore, dayBefore, dayAfter] = [dayInIndia(8), dayInIndia(9), dayInIndia(101)];
    const notBefore = `Enter a date on or after ${typedDate(firstDay)}, the first day of the contract.`;
    const notAfter = `Enter a date on or before ${typedDate(lastDay)}, the last day of the contract.`;
    const twice = "This designation already has a rate from that day.";
    const designations: string[] = [];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const saves = watchSaves(page, newEngagementPath(client.id));
      const developer = await createDesignationRecord(api, `${prefix} Developer`);
      designations.push(developer.id);

      await newPage.goto(client.id);
      await newPage.name.fill("Website rebuild");
      await newPage.startsOn.fill(typedDate(firstDay));
      await newPage.endsOn.fill(typedDate(dayBefore));
      const [first, second, third] = [newPage.rate(1), newPage.rate(2), newPage.rate(3)];
      await newPage.choose(first.designation, developer.name);
      await newPage.addRate.click();
      await newPage.choose(second.designation, developer.name);
      await second.rate.fill("0");
      await newPage.addRate.click();
      await newPage.choose(third.designation, developer.name);
      await third.rate.fill("1700");
      await third.from.fill(typedDate(twoDaysBefore));
      await newPage.orderNumber.fill("PO/2026/17/REVISED");
      await newPage.reminderDays.fill("366");
      await newPage.save.click();

      await expect(newPage.endsOn, "the first wrong box a person meets").toBeFocused();
      await expectRefused(newPage, newPage.endsOn, notBefore);
      await expectRefused(newPage, first.rate, "Enter the rate.");
      await expectRefused(newPage, second.rate, "Enter an amount of at least ₹0.01.");
      await expectRefused(newPage, second.from, twice);
      await expectRefused(newPage, third.from, notBefore);
      await expectRefused(newPage, newPage.orderNumber, "Use 16 characters or fewer.");
      await expectRefused(
        newPage,
        newPage.reminderDays,
        "Enter a whole number of days from 0 to 365, or leave it empty.",
      );
      expect(saves.count(), "Server Function calls").toBe(0);

      await newPage.endsOn.fill(typedDate(lastDay));
      await third.from.fill(typedDate(dayAfter));
      await newPage.orderNumber.fill("");
      await newPage.orderDate.fill(typedDate(firstDay));
      await newPage.orderDate.press("Tab");
      await expect(newPage.endsOn).not.toHaveAttribute("aria-invalid");
      await expectRefused(newPage, third.from, notAfter);
      await expectRefused(
        newPage,
        newPage.orderNumber,
        "Enter the order's number too, or leave its date empty.",
      );

      await newPage.orderNumber.fill("PO/2026/17");
      await expect(newPage.orderNumber).not.toHaveAttribute("aria-invalid");
      await first.rate.fill("1500.555");
      await expect(first.rate, "a third decimal is not taken").toHaveValue("1500.55");
      await newPage.reminderDays.fill("");
      await second.remove.click();
      await expect(newPage.rates).toHaveCount(2);
      await expect(newPage.reminderDays, "the mouse leaves the focus where it was").toBeFocused();
      await expect(second.rate, "the third rate moves up").toHaveValue("1,700.00");
      await expectRefused(newPage, second.from, notAfter);
      await second.from.fill(typedDate(laterDay));
      await newPage.save.click();

      await expect(shell.toast("Added Website rebuild.")).toBeVisible();
      await expect(contractPage.heading).toHaveText("Website rebuild");
      expect(await contractPage.rates()).toEqual([
        { Designation: developer.name, Rate: "₹1,500.55 per hour", From: typedDate(firstDay) },
        { Designation: developer.name, Rate: "₹1,700.00 per hour", From: typedDate(laterDay) },
      ]);
      await expect(contractPage.detail("Email before the end")).toHaveText("No email");
      expect(saves.count(), "Server Function calls").toBe(1);
    } finally {
      await removeClients(api, prefix);
      await removeRecords(api, { designations });
    }
  });

  // A box says what is wrong with it once it loses the focus, which moves what stands below it while the button of the mouse is
  // still down.
  test("takes a slow click on a choice, a calendar or Cancel below a box that was left empty", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const newPage = new NewEngagementPage(page);
    const editPage = new EditEngagementPage(page);
    const prefix = uniquePrefix("contract");
    const slowly = { delay: 100 };
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const { id } = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );

      await newPage.goto(client.id);
      await newPage.name.focus();
      await newPage.billingChoice("Milestones").click(slowly);
      await expect(newPage.billingChoice("Milestones")).toBeChecked();
      await expect(newPage.milestones).toHaveCount(1);
      await newPage.name.focus();
      await newPage.calendarButton(newPage.startsOn).click(slowly);
      await expect(newPage.calendar).toBeVisible();
      await page.keyboard.press("Escape");
      await expect(newPage.calendar).toBeHidden();
      await expectRefused(newPage, newPage.name, "Enter a name for the contract.");

      await newPage.goto(client.id);
      await newPage.name.focus();
      await newPage.cancel.click(slowly);
      await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
      await shell.waitUntilLoaded();

      await editPage.goto(client.id, id);
      await editPage.name.fill("");
      await editPage.cancel.click(slowly);
      await expect(page).toHaveURL((url) => url.pathname === engagementPath(client.id, id));
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("names a person who cannot sign in any more and a deleted designation beside their boxes, and keeps the rest", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const newPage = new NewEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const [asha, ravi] = [`${prefix} Asha`, `${prefix} Ravi`];
    const today = typedDate(dayInIndia());
    const designations: string[] = [];
    const people: string[] = [];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const developer = await createDesignationRecord(api, `${prefix} Developer`);
      const tester = await createDesignationRecord(api, `${prefix} Tester`);
      designations.push(developer.id, tester.id);
      const leaving = await registerPersonRecord(api, {
        displayName: asha,
        workEmail: `${prefix}-asha@example.com`,
      });
      const staying = await registerPersonRecord(api, {
        displayName: ravi,
        workEmail: `${prefix}-ravi@example.com`,
      });
      people.push(leaving.id, staying.id);
      const [first, second] = [newPage.rate(1), newPage.rate(2)];

      await newPage.goto(client.id);
      await newPage.name.fill("Website rebuild");
      await newPage.startsOn.fill(today);
      await newPage.choose(first.designation, developer.name);
      await first.rate.fill("1500");
      await newPage.addRate.click();
      await newPage.choose(second.designation, tester.name);
      await second.rate.fill("1200");
      await newPage.choose(newPage.responsible, asha);
      await deactivatePersonRecord(api, leaving);
      expect((await api.delete(`${designationsApi}/${tester.id}`)).status(), "the designation deleted").toBe(
        204,
      );

      await newPage.save.click();
      await expect(newPage.summary).toBeFocused();
      await expectRefused(
        newPage,
        newPage.responsible,
        "The person responsible cannot sign in to the ERP; choose somebody who can.",
      );
      await newPage.choose(newPage.responsible, ravi);
      await newPage.save.click();
      await expectRefused(
        newPage,
        second.designation,
        "The company has no such designation, or it was deleted; choose another one.",
      );
      await expect(first.designation).not.toHaveAttribute("aria-invalid");
      await expect(newPage.responsible).not.toHaveAttribute("aria-invalid");
      await second.remove.click();
      await newPage.save.click();

      await expect(shell.toast("Added Website rebuild.")).toBeVisible();
      await expect(contractPage.heading).toHaveText("Website rebuild");
      await expect(contractPage.detail("Person responsible")).toHaveText(ravi);
      expect(await contractPage.rates()).toEqual([
        { Designation: developer.name, Rate: "₹1,500.00 per hour", From: today },
      ]);
    } finally {
      await removeClients(api, prefix);
      await removeRecords(api, { people, designations });
    }
  });

  test("opens the added contract at once, and stores its files while the person goes on", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const contracts = new ClientEngagements(page);
    const newPage = new NewEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const clientName = `${prefix} Private Limited`;
    const questions: string[] = [];
    page.on("dialog", (dialog) => {
      questions.push(dialog.type());
      void dialog.dismiss();
    });
    try {
      const client = await addClient(api, registeredClient(clientName));
      const release = await holdUploads(page, /\/records\/clients\.core\.engagements\/[^/]+\/files$/);

      await newPage.goto(client.id);
      await newPage.name.fill("Website rebuild");
      await newPage.startsOn.fill(typedDate(dayInIndia()));
      await newPage.billingChoice("A fixed price").click();
      await newPage.price.fill("150000");
      await newPage.files.choose(png({ name: "agreement.png" }));
      await newPage.files.choose(png({ name: "annexure.png" }));
      await newPage.save.click();

      await expect(contractPage.heading).toHaveText("Website rebuild");
      await expect(contractPage.files.empty).toBeVisible();
      await expect(shell.toast("Storing file 1 of 2…")).toBeVisible();
      await contractPage.client.click();
      await expect(clientPage.heading).toHaveText(clientName);
      await expect(shell.toast("Storing file 1 of 2…"), "on the page the person went on to").toBeVisible();
      await page.evaluate(() => window.location.reload());
      await expect
        .poll(() => questions, "the browser asks before it loses the files")
        .toEqual(["beforeunload"]);

      release();
      await expect(shell.toast("Stored 2 files.")).toBeVisible();
      await contracts.nameLink("Website rebuild").click();
      await expect(contractPage.files.names).toHaveCount(2);
      await contractPage.waitUntilInteractive();
      await page.reload();
      await expect(contractPage.files.names).toHaveCount(2);
      expect(questions, "nothing to ask once the files are stored").toHaveLength(1);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test.describe("with a file that is not what its name says", () => {
    test.use({ expectedConsoleError: /the server responded with a status of 415/ });

    test("keeps the files it can store, and names the one it could not", async ({ page, api }) => {
      test.slow();
      const shell = new AppShell(page);
      const newPage = new NewEngagementPage(page);
      const contractPage = new EngagementPage(page);
      const prefix = uniquePrefix("contract");
      try {
        const client = await addClient(api, registeredClient(`${prefix} Private Limited`));

        await newPage.goto(client.id);
        await expect(newPage.files.count).toHaveText("No file is chosen.");
        await newPage.files.choose({
          name: "agreement.exe",
          mimeType: "application/x-msdownload",
          buffer: Buffer.from("MZ"),
        });
        await expect(newPage.files.refusal).toHaveText(
          "agreement.exe: files of this type cannot be uploaded.",
        );
        await newPage.files.choose({ name: "empty.png", mimeType: "image/png", buffer: Buffer.alloc(0) });
        await expect(newPage.files.refusal).toHaveText("empty.png: the file is empty.");
        await expect(newPage.files.files).toHaveCount(0);

        await newPage.files.choose(png({ name: "draft.png" }));
        await newPage.files.choose(png({ name: "agreement.png" }));
        await newPage.files.choose({
          name: "not-a-picture.png",
          mimeType: "image/png",
          buffer: Buffer.from("not a picture"),
        });
        await expect(newPage.files.refusal, "gone once a file is taken").toHaveCount(0);
        await expect(newPage.files.count).toHaveText("3 files are chosen.");
        await newPage.files.removeButton("draft.png").click();
        await expect(newPage.files.count).toHaveText("2 files are chosen.");
        await expect(newPage.files.count, "the removed file's button is gone").toBeFocused();

        await newPage.name.fill("Website rebuild");
        await newPage.startsOn.fill(typedDate(dayInIndia()));
        await newPage.billingChoice("A fixed price").click();
        await newPage.price.fill("150000");
        await newPage.save.click();
        await expect(shell.toast("Added Website rebuild.")).toBeVisible();
        await expect(shell.toast("not-a-picture.png was not stored.")).toBeVisible();
        await expect(shell.toast("Stored 1 of 2 files.")).toBeVisible();
        await expect(contractPage.heading).toHaveText("Website rebuild");
        await expect(contractPage.files.names).toHaveText(["agreement.png"]);
      } finally {
        await removeClients(api, prefix);
      }
    });
  });

  test("keeps a designation that was deleted and a person who left while something else is changed", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const editPage = new EditEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const [developer, asha] = [`${prefix} Developer`, `${prefix} Asha`];
    const firstDay = dayInIndia(-10);
    const designations: string[] = [];
    const people: string[] = [];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const designation = await createDesignationRecord(api, developer);
      designations.push(designation.id);
      const responsible = await registerPersonRecord(api, {
        displayName: asha,
        workEmail: `${prefix}@example.com`,
        dateOfJoining: dayInIndia(-400),
      });
      people.push(responsible.id);
      const added = await addEngagement(api, client.id, {
        name: "Website rebuild",
        startsOn: firstDay,
        billing: "timeWorked",
        rates: [{ designationId: designation.id, unit: "hour", amount: 1500, effectiveFrom: firstDay }],
        responsibleId: responsible.id,
        reminderDays: 30,
      });
      expect(
        (await api.delete(`${designationsApi}/${designation.id}`)).status(),
        "the designation deleted",
      ).toBe(204);
      await deactivatePersonRecord(api, responsible);

      await editPage.goto(client.id, added.id);
      await expect(editPage.rate(1).designation).toHaveValue(`${developer} (deleted)`);
      await expect(editPage.responsible).toHaveValue(asha);
      await editPage.name.fill("Website care");
      await editPage.save.click();
      await expect(shell.toast("Saved the details of Website rebuild.")).toBeVisible();
      await expect(contractPage.heading).toHaveText("Website care");
      expect(await readEngagement(api, client.id, added.id)).toMatchObject({
        name: "Website care",
        responsibleId: responsible.id,
        rates: [{ designationId: designation.id, amount: 1500 }],
      });
    } finally {
      await removeClients(api, prefix);
      await removeRecords(api, { people, designations });
    }
  });

  test("changes one milestone of a contract and takes another out, and leaves the rest as it was", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const editPage = new EditEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const [designDay, releaseDay, laterDay, handoverDay] = [
      dayInIndia(20),
      dayInIndia(50),
      dayInIndia(60),
      dayInIndia(80),
    ];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const added = await addEngagement(api, client.id, {
        name: "Mobile app",
        startsOn: dayInIndia(-10),
        billing: "milestones",
        milestones: [
          { name: "Design", amount: 100_000, expectedOn: designDay },
          { name: "Release", amount: 200_000, expectedOn: releaseDay },
          { name: "Handover", amount: 50_000.5, expectedOn: handoverDay },
        ],
        responsibleId: await ownRecordId(api),
      });
      const [first, second, third] = [editPage.milestone(1), editPage.milestone(2), editPage.milestone(3)];

      await editPage.goto(client.id, added.id);
      await expect(editPage.billingChoice("Milestones")).toBeChecked();
      for (const [box, value] of [
        [first.name, "Design"],
        [first.amount, "1,00,000.00"],
        [first.expectedOn, typedDate(designDay)],
        [second.name, "Release"],
        [second.amount, "2,00,000.00"],
        [second.expectedOn, typedDate(releaseDay)],
        [third.name, "Handover"],
        [third.amount, "50,000.50"],
        [third.expectedOn, typedDate(handoverDay)],
      ] as const) {
        await expect(box).toHaveValue(value);
      }

      await second.amount.fill("225000");
      await second.expectedOn.fill(typedDate(laterDay));
      await first.remove.click();
      await expect(editPage.milestones).toHaveCount(2);
      await expect(first.name, "the second milestone moves up").toHaveValue("Release");
      await expect(first.expectedOn, "the box that had the focus moves up with it").toBeFocused();
      await editPage.save.click();

      await expect(shell.toast("Saved the details of Mobile app.")).toBeVisible();
      await expect(contractPage.amounts).toContainText("₹2,75,000.50 in all.");
      expect(await contractPage.milestones()).toEqual([
        { Milestone: "Release", Amount: "₹2,25,000.00", "Expected on": typedDate(laterDay) },
        { Milestone: "Handover", Amount: "₹50,000.50", "Expected on": typedDate(handoverDay) },
      ]);
      const [, release, handover] = added.milestones;
      expect(
        (await readEngagement(api, client.id, added.id)).milestones,
        "the same two milestones, the first of them changed",
      ).toEqual([{ ...release, amount: 225_000, expectedOn: laterDay }, handover]);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("adds a contract with the keyboard alone, its dates from the calendar", async ({
    page,
    api,
    person,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const contracts = new ClientEngagements(page);
    const newPage = new NewEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const today = typedDate(dayInIndia());
    const press = (key: string) => page.keyboard.press(key);
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      // Added together with the key press, the listener can come too late for the dialog.
      page.on("filechooser", (chooser) => void chooser.setFiles(png({ name: "agreement.png" })));

      await clientPage.goto(client.id);
      await tabOntoLink(page, contracts.addLink);
      await press("Enter");
      await expect(newPage.save).toBeEnabled();

      await newPage.name.focus();
      await page.keyboard.type("Website care");
      await press("Tab");
      await expect(newPage.startsOn).toBeFocused();
      await press("Tab");
      await expect(newPage.calendarButton(newPage.startsOn)).toBeFocused();
      await press("Enter");
      await expect(newPage.calendar).toBeVisible();
      await press("Enter");
      await expect(newPage.calendar).toBeHidden();
      await expect(newPage.startsOn).toHaveValue(today);
      await expect(newPage.calendarButton(newPage.startsOn)).toBeFocused();
      await press("Tab");
      await expect(newPage.endsOn).toBeFocused();
      await press("Tab");
      await press("Tab");
      await expect(newPage.billingChoice("Time worked")).toBeFocused();
      await pressArrowUntilChecked(page, "ArrowDown", newPage.billingChoice("A fixed price"));
      await pressArrowUntilChecked(page, "ArrowDown", newPage.billingChoice("An amount a month"));
      await press("Tab");
      await expect(newPage.amountAMonth).toBeFocused();
      await page.keyboard.type("75000");
      await press("Tab");
      await expect(newPage.orderNumber).toBeFocused();
      await page.keyboard.type("PO/2026/18");
      await press("Tab");
      await expect(newPage.orderDate).toBeFocused();
      await press("Tab");
      await expect(newPage.calendarButton(newPage.orderDate)).toBeFocused();
      await press("Tab");
      await expect(newPage.files.chooseFile).toBeFocused();
      await press("Enter");
      await expect(newPage.files.count).toHaveText("1 file is chosen.");
      await newPage.files.chooseFile.focus();
      await press("Tab");
      await expect(newPage.files.removeButton("agreement.png")).toBeFocused();
      await press("Tab");
      await expect(newPage.responsible).toBeFocused();
      await expect(newPage.responsible).toHaveValue(person?.name ?? "");
      await newPage.reminderDays.focus();
      await press("ControlOrMeta+A");
      await page.keyboard.type("10");
      await press("Enter");

      await expect(shell.toast("Added Website care.")).toBeVisible();
      await expect(contractPage.heading).toHaveText("Website care");
      await expect(contractPage.detail("Starts on")).toHaveText(today);
      await expect(contractPage.detail("Amount")).toHaveText("₹75,000.00 a month");
      await expect(contractPage.detail("Client's order number")).toHaveText("PO/2026/18");
      await expect(contractPage.files.names).toHaveText(["agreement.png"]);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("sets a rate, adds another and takes it out with the keyboard alone", async ({ page, api }) => {
    test.slow();
    const shell = new AppShell(page);
    const newPage = new NewEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    const firstDay = typedDate(dayInIndia());
    const press = (key: string) => page.keyboard.press(key);
    const [hour, day] = [
      page.getByRole("option", { name: "Hour", exact: true }),
      page.getByRole("option", { name: "Day", exact: true }),
    ];
    const designations: string[] = [];
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const developer = await createDesignationRecord(api, `${prefix} Developer`);
      designations.push(developer.id);
      const [first, second] = [newPage.rate(1), newPage.rate(2)];

      await newPage.goto(client.id);
      await newPage.name.fill("Website care");
      await newPage.startsOn.fill(firstDay);
      await newPage.choose(first.designation, developer.name);
      await press("Tab");
      await expect(first.rate).toBeFocused();
      await page.keyboard.type("12000");
      await press("Tab");
      await expect(first.per).toBeFocused();
      await press("Enter");
      await expect(hour).toBeFocused();
      await press("ArrowDown");
      await expect(day).toBeFocused();
      await press("Enter");
      await expect(day).toBeHidden();
      await expect(first.per).toBeFocused();
      await expect(first.per).toHaveText("Day");
      await press("Tab");
      await expect(first.from).toBeFocused();
      await press("Tab");
      await press("Tab");
      await expect(newPage.addRate).toBeFocused();
      await press("Enter");
      await expect(second.designation).toBeFocused();
      await expect(second.per, "a new rate is per what the one before it is").toHaveText("Day");
      await press("Shift+Tab");
      await expect(second.remove).toBeFocused();
      await press("Enter");
      await expect(newPage.rates).toHaveCount(1);
      await expect(newPage.addRate, "the removed rate's button is gone").toBeFocused();
      await newPage.name.press("Enter");

      await expect(shell.toast("Added Website care.")).toBeVisible();
      await expect(contractPage.heading).toHaveText("Website care");
      expect(await contractPage.rates()).toEqual([
        { Designation: developer.name, Rate: "₹12,000.00 per day", From: firstDay },
      ]);
    } finally {
      await removeClients(api, prefix);
      await removeRecords(api, { designations });
    }
  });

  test("Cancel leaves the add page for the client and the edit page for the contract, saving nothing", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const newPage = new NewEngagementPage(page);
    const editPage = new EditEngagementPage(page);
    const contractPage = new EngagementPage(page);
    const prefix = uniquePrefix("contract");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const added = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );
      const additions = watchSaves(page, newEngagementPath(client.id));
      const changes = watchSaves(page, editEngagementPath(client.id, added.id));

      await newPage.goto(client.id);
      await newPage.name.fill("Never added");
      await newPage.cancel.click();
      await expect(page).toHaveURL((url) => url.pathname === clientPath(client.id));
      await expect(clientPage.heading).toHaveText(`${prefix} Private Limited`);
      await new AppShell(page).waitUntilLoaded();

      await editPage.goto(client.id, added.id);
      await editPage.name.fill("Never changed");
      await editPage.cancel.click();
      await expect(page).toHaveURL((url) => url.pathname === engagementPath(client.id, added.id));
      await expect(contractPage.heading).toHaveText("Website rebuild");

      expect(additions.count() + changes.count(), "Server Function calls").toBe(0);
      expect(await readEngagements(api, client.id), "the contracts with the client").toHaveLength(1);
      expect((await readEngagement(api, client.id, added.id)).version, "the contract unchanged").toBe(
        added.version,
      );
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("says that the contract or its client no longer exists when someone else deleted it", async ({
    page,
    api,
  }) => {
    test.slow();
    const newPage = new NewEngagementPage(page);
    const editPage = new EditEngagementPage(page);
    const prefix = uniquePrefix("contract");
    try {
      const client = await addClient(api, registeredClient(`${prefix} Private Limited`));
      const added = await addEngagement(
        api,
        client.id,
        fixedPriceContract("Website rebuild", await ownRecordId(api)),
      );

      await editPage.goto(client.id, added.id);
      expect(
        (await api.delete(engagementApi(client.id, added.id))).status(),
        "the contract deleted elsewhere",
      ).toBe(204);
      await editPage.save.click();
      await expect(editPage.summary).toContainText("This contract no longer exists.");

      await newPage.goto(client.id);
      await newPage.name.fill("Website care");
      await newPage.startsOn.fill(typedDate(dayInIndia()));
      await newPage.billingChoice("A fixed price").click();
      await newPage.price.fill("150000");
      expect((await api.delete(clientApi(client.id))).status(), "the client deleted elsewhere").toBe(204);
      await newPage.save.click();
      await expect(newPage.summary).toContainText("This client no longer exists.");
    } finally {
      await removeClients(api, prefix);
    }
  });
});
