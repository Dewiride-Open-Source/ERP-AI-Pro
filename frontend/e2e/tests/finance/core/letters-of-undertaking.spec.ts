import {
  changeLetter,
  companyGstLock,
  enterCompanyGstin,
  enterLetter,
  financialYear,
  readCompanyGst,
  removeLetter,
  resetCompanyGst,
} from "../../../fixtures/records/company-gst";
import { triesToCloseWhileSaving } from "../../../fixtures/saving-dialogs";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { expect, test, themes } from "../../../fixtures/test";
import { gstRegistrationPath, GstRegistrationPage } from "../../../pages/finance/core/gst-registration.page";
import { LettersOfUndertaking } from "../../../pages/finance/core/letters-of-undertaking.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const companyNumber = "27AAAAA0000A1Z5";

const thisYear = financialYear();

const nextYear = financialYear(1);

const lastYear = financialYear(-1);

const firstYearOfGst = 2017;

const numberHint = "The reference number (ARN) the GST portal gave the LUT.";

const missingThisYear = `There is no LUT for ${thisYear}, the current financial year. Until it is entered, invoices to SEZ units and to clients outside India carry IGST.`;

test.describe("the company's letters of undertaking", { lock: companyGstLock }, () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("are added for a year each, changed and deleted, with a warning while this year has none", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const registration = new GstRegistrationPage(page);
        const letters = new LettersOfUndertaking(page);
        await resetCompanyGst(api);
        await enterCompanyGstin(api, companyNumber);

        await registration.goto();
        await expect(letters.missingThisYear).toHaveText(missingThisYear);
        await expect(letters.empty).toHaveText("No LUT is entered yet.");
        await capture("letters-of-undertaking-none", letters.card);

        await letters.addButton.click();
        await expect(letters.dialog).toMatchAriaSnapshot(`
          - dialog "Add an LUT":
            - heading "Add an LUT" [level=2]
            - paragraph: The letter of undertaking the company gave on the GST portal for a financial year.
            - group:
              - text: Financial year
              - combobox "Financial year" [required]: ${thisYear}
              - paragraph: An LUT is valid for one financial year, from 1 April to 31 March.
            - group:
              - text: LUT number
              - textbox "LUT number" [required]
              - paragraph: The reference number (ARN) the GST portal gave the LUT.
            - button "Cancel"
            - button "Add the LUT"
            - button "Close"
        `);
        await letters.save.click();
        await expect(letters.number).toHaveAccessibleDescription(
          `${numberHint} Enter the number of the LUT.`,
        );
        await letters.number.fill("AD_27");
        await expect(letters.number).toHaveAccessibleDescription(
          `${numberHint} Use at most 50 letters, digits, slashes and hyphens.`,
        );
        await capture("letter-of-undertaking-malformed", letters.dialog);
        await letters.number.fill(" ad27 0326 000000a ");
        await registration.saved(() => letters.save.click());
        await expect(shell.toast(`Added the LUT for ${thisYear}.`)).toBeVisible();
        await expect(letters.dialog).toBeHidden();
        await expect(letters.missingThisYear).toHaveCount(0);
        await expect(letters.numberOf(thisYear)).toHaveText("AD270326000000A");
        await expect(letters.letter(thisYear)).toContainText("This year");
        await expect(letters.addButton).toBeFocused();

        await letters.addButton.click();
        await expect(letters.year).toHaveText(nextYear);
        await letters.year.click();
        await expect(letters.yearOption(thisYear)).toHaveCount(0);
        await expect(letters.yearOption("2017-18")).toHaveCount(1);
        await letters.yearOption(lastYear).click();
        await expect(letters.year).toHaveText(lastYear);
        await letters.number.fill("AD270325000000A");
        await registration.saved(() => letters.save.click());
        await expect(letters.years).toHaveText([thisYear, lastYear]);
        await capture("letters-of-undertaking", letters.card);

        await letters.change(lastYear).click();
        await expect(letters.dialog.getByRole("heading")).toHaveText(`Change the LUT for ${lastYear}`);
        await expect(letters.year).toHaveCount(0);
        await expect(letters.number).toHaveValue("AD270325000000A");
        await letters.number.fill("AD270325000000B");
        await registration.saved(() => letters.save.click());
        await expect(shell.toast(`Changed the LUT for ${lastYear}.`)).toBeVisible();
        await expect(letters.numberOf(lastYear)).toHaveText("AD270325000000B");
        await expect(letters.change(lastYear)).toBeFocused();

        await letters.delete(thisYear).click();
        await letters.answer(thisYear, "Keep the LUT");
        await expect(letters.years).toHaveText([thisYear, lastYear]);
        await letters.delete(thisYear).click();
        await registration.saved(() => letters.answer(thisYear, "Delete"));
        await expect(shell.toast(`Deleted the LUT for ${thisYear}.`)).toBeVisible();
        await expect(letters.years).toHaveText([lastYear]);
        await expect(letters.missingThisYear).toHaveText(missingThisYear);
        await expect(letters.heading).toBeFocused();
      });
    });
  }

  test("tells a person what someone else did to an LUT after the page was loaded", async ({ page, api }) => {
    test.slow();
    const shell = new AppShell(page);
    const registration = new GstRegistrationPage(page);
    const letters = new LettersOfUndertaking(page);
    await resetCompanyGst(api);
    await enterCompanyGstin(api, companyNumber);
    const [letter] = (await enterLetter(api, thisYear, "AD270326000000A")).lettersOfUndertaking;

    await registration.goto();
    await changeLetter(api, thisYear, "AD270326000000B", letter?.version);
    await letters.change(thisYear).click();
    await letters.number.fill("AD270326000000C");
    await letters.save.click();
    await expect(letters.summary).toContainText(
      "Someone else changed this LUT after the page was loaded. Reload the page, then try again.",
    );
    await letters.cancel.click();

    await enterLetter(api, lastYear, "AD270325000000A");
    await letters.addButton.click();
    await letters.year.click();
    await letters.yearOption(lastYear).click();
    await letters.number.fill("AD270325000000B");
    await letters.save.click();
    await expect(letters.summary).toContainText(
      "Someone else added the LUT for that financial year after the page was loaded. Reload the page to see it.",
    );
    await letters.cancel.click();

    await removeLetter(api, thisYear);
    await letters.change(thisYear).click();
    await letters.number.fill("AD270326000000D");
    await letters.save.click();
    await expect(letters.summary).toContainText(
      "Someone else deleted this LUT. Reload the page to see the LUTs as they are now.",
    );
    await letters.cancel.click();

    await letters.delete(thisYear).click();
    await registration.saved(() => letters.answer(thisYear, "Delete"));
    await expect(shell.toast(`The LUT for ${thisYear} is not in the list any more.`)).toContainText(
      "It had already been deleted.",
    );
    await expect(letters.years).toHaveText([lastYear]);
    expect((await readCompanyGst(api)).lettersOfUndertaking.map((entered) => entered.number)).toEqual([
      "AD270325000000A",
    ]);
  });

  test("are added with the keyboard alone, and the dialog stays open while it saves", async ({
    page,
    api,
  }) => {
    const shell = new AppShell(page);
    const registration = new GstRegistrationPage(page);
    const letters = new LettersOfUndertaking(page);
    await resetCompanyGst(api);
    await enterCompanyGstin(api, companyNumber);
    await registration.goto();

    await letters.addButton.focus();
    await page.keyboard.press("Enter");
    await expect(letters.year).toBeFocused();
    await page.keyboard.press("Enter");
    await expect(letters.yearOption(thisYear)).toBeFocused();
    await page.keyboard.press("ArrowDown");
    await expect(letters.yearOption(lastYear)).toBeFocused();
    await page.keyboard.press("Enter");
    await expect(letters.year).toHaveText(lastYear);
    await expect(letters.year).toBeFocused();
    await page.keyboard.press("Tab");
    await expect(letters.number).toBeFocused();
    await page.keyboard.type("AD270325000000A");
    const release = await holdServerFunctionCalls(page, gstRegistrationPath);
    await page.keyboard.press("Enter");
    await expect(letters.save).toHaveAttribute("aria-busy", "true");
    await triesToCloseWhileSaving(page, letters.dialog, [letters.cancel, letters.close]);
    release();
    await expect(shell.toast(`Added the LUT for ${lastYear}.`)).toBeVisible();
    await expect(letters.years).toHaveText([lastYear]);
    await expect(letters.addButton).toBeFocused();
  });

  test("give focus to their heading once every year has its LUT, because nothing is left to add", async ({
    page,
    api,
  }) => {
    test.slow();
    const registration = new GstRegistrationPage(page);
    const letters = new LettersOfUndertaking(page);
    const yearsSinceTheFirst = Number(thisYear.slice(0, 4)) - firstYearOfGst;
    const yearsToNow = Array.from({ length: yearsSinceTheFirst + 1 }, (_, back) => financialYear(-back));
    await resetCompanyGst(api);
    await enterCompanyGstin(api, companyNumber);
    for (const year of yearsToNow) await enterLetter(api, year, "AD270326000000A");

    await registration.goto();
    await expect(letters.years).toHaveText(yearsToNow);
    await letters.addButton.click();
    await expect(letters.year).toHaveText(nextYear);
    await letters.number.fill("AD270327000000A");
    await registration.saved(() => letters.save.click());
    await expect(letters.years).toHaveText([nextYear, ...yearsToNow]);
    await expect(letters.addButton).toHaveCount(0);
    await expect(letters.heading).toBeFocused();
  });
});
