import { randomUUID } from "node:crypto";

import {
  companyGstLock,
  enterCompanyGstin,
  enterLetter,
  financialYear,
  gstRegistrationApi,
  letterApi,
  lettersApi,
  readCompanyGst,
  resetCompanyGst,
} from "../../../fixtures/records/company-gst";
import { assignRoles } from "../../../fixtures/records/person-records";
import { expect, forEachTheme, test, themes } from "../../../fixtures/test";
import { gstRegistrationPath, GstRegistrationPage } from "../../../pages/finance/core/gst-registration.page";
import { LettersOfUndertaking } from "../../../pages/finance/core/letters-of-undertaking.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const companyNumber = "27AAAAA0000A1Z5";

const letterNumber = "AD270326000000A";

const thisYear = financialYear();

const forbidden = "You do not have permission to do this.";

test.describe("the GST registration for a finance person", { lock: companyGstLock }, () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("takes the company's GST number and the LUT of the year", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const registration = new GstRegistrationPage(page);
        const letters = new LettersOfUndertaking(page);
        await assignRoles(request, person, ["finance"]);
        await resetCompanyGst(api);

        await registration.goto();
        await registration.changeButton.click();
        await registration.gstin.fill(companyNumber);
        await registration.saved(() => registration.save.click());
        await expect(registration.number.getByRole("definition")).toHaveText([
          companyNumber,
          "Maharashtra (27)",
        ]);
        await letters.addButton.click();
        await letters.number.fill(letterNumber);
        await registration.saved(() => letters.save.click());
        await expect(shell.toast(`Added the LUT for ${thisYear}.`)).toBeVisible();
        await expect(letters.numberOf(thisYear)).toHaveText(letterNumber);
        await expect(letters.delete(thisYear)).toBeVisible();
        await capture("gst-registration-finance");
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
    const registration = new GstRegistrationPage(page);
    const letters = new LettersOfUndertaking(page);
    await assignRoles(request, person, ["finance"]);
    await resetCompanyGst(api);
    await enterCompanyGstin(api, companyNumber);
    const entered = await enterLetter(api, thisYear, letterNumber);
    await registration.goto();
    await assignRoles(request, person, ["manager"]);
    try {
      await registration.changeButton.click();
      await registration.gstin.fill("08AAAAA0000A1Z5");
      await registration.save.click();
      await expect(registration.summary).toContainText(forbidden);
      await registration.cancel.click();

      await letters.addButton.click();
      await letters.number.fill("AD270327000000A");
      await letters.save.click();
      await expect(letters.summary).toContainText(forbidden);
      await letters.cancel.click();

      await letters.change(thisYear).click();
      await letters.number.fill("AD270326000000B");
      await letters.save.click();
      await expect(letters.summary).toContainText(forbidden);
      await letters.cancel.click();

      await letters.delete(thisYear).click();
      await letters.answer(thisYear, "Delete");
      await expect(letters.refusal(thisYear)).toHaveText(forbidden);
      expect(await readCompanyGst(api), "the registration after the refusals").toEqual(entered);
    } finally {
      await assignRoles(request, person, ["finance"]);
    }
  });
});

test.describe("the GST registration for a manager", { lock: companyGstLock }, () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("is there to read, and neither the page nor the API lets them change it", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const registration = new GstRegistrationPage(page);
        const letters = new LettersOfUndertaking(page);
        await assignRoles(request, person, ["finance"]);
        await resetCompanyGst(api);
        await assignRoles(request, person, ["manager"]);
        try {
          await registration.goto();
          await expect(registration.missing).toBeVisible();
          await expect(page.getByRole("main").getByRole("button")).toHaveCount(0);

          await assignRoles(request, person, ["finance"]);
          const { version } = await enterCompanyGstin(api, companyNumber);
          const entered = await enterLetter(api, thisYear, letterNumber);
          await assignRoles(request, person, ["manager"]);
          await registration.goto();
          await expect(registration.number.getByRole("definition")).toHaveText([
            companyNumber,
            "Maharashtra (27)",
          ]);
          await expect(letters.numberOf(thisYear)).toHaveText(letterNumber);
          await expect(page.getByRole("main").getByRole("button")).toHaveCount(0);
          await capture("gst-registration-manager");

          const [letter] = entered.lettersOfUndertaking;
          const answers = [
            {
              asked: "a first number",
              response: await api.post(gstRegistrationApi, {
                headers: { "Idempotency-Key": randomUUID() },
                data: { gstin: "08AAAAA0000A1Z5" },
              }),
            },
            {
              asked: "a new number",
              response: await api.put(gstRegistrationApi, { data: { gstin: "08AAAAA0000A1Z5", version } }),
            },
            {
              asked: "an LUT",
              response: await api.post(lettersApi, {
                headers: { "Idempotency-Key": randomUUID() },
                data: { financialYear: financialYear(1), number: letterNumber },
              }),
            },
            {
              asked: "a change of an LUT",
              response: await api.put(letterApi(thisYear), {
                data: { number: "AD270326000000B", version: letter?.version },
              }),
            },
            { asked: "a deletion of an LUT", response: await api.delete(letterApi(thisYear)) },
          ];
          for (const { asked, response } of answers) {
            expect(response.status(), asked).toBe(403);
            expect(await response.json(), asked).toMatchObject({ code: "request.forbidden" });
          }
          expect(await readCompanyGst(api), "the registration after the refusals").toEqual(entered);
        } finally {
          await assignRoles(request, person, ["finance"]);
        }
      });
    });
  }
});

test.describe("the GST registration for an employee", () => {
  forEachTheme(
    "is left out of the navigation, and its page tells them they have no access",
    async ({ page, capture }) => {
      const shell = new AppShell(page);

      await page.goto(gstRegistrationPath);
      await expect(
        page.getByRole("heading", { name: "You do not have access to this page", level: 1 }),
      ).toBeVisible();
      await expect(page).toHaveTitle("No access · ERP-AI-Pro");
      await expect(page.getByTestId("gst-registration")).toHaveCount(0);
      await capture("gst-registration-no-access");
      await shell.openNavigation();
      await expect(shell.primaryNavigation).toBeVisible();
      await expect(shell.navigationLink("GST registration")).toHaveCount(0);
      await shell.closeDrawer();
    },
  );

  test("the API refuses them the registration", async ({ api }) => {
    const response = await api.get(gstRegistrationApi);

    expect(response.status()).toBe(403);
    expect(await response.json()).toMatchObject({ code: "request.forbidden" });
  });
});
