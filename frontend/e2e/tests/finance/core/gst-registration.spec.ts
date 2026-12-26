import {
  changeCompanyGstin,
  companyGstLock,
  enterCompanyGstin,
  enterLetter,
  financialYear,
  resetCompanyGst,
} from "../../../fixtures/records/company-gst";
import { triesToCloseWhileSaving } from "../../../fixtures/saving-dialogs";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { expect, test, themes } from "../../../fixtures/test";
import { gstRegistrationPath, GstRegistrationPage } from "../../../pages/finance/core/gst-registration.page";
import { LettersOfUndertaking } from "../../../pages/finance/core/letters-of-undertaking.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const maharashtra = "27AAAAA0000A1Z5";

const rajasthan = "08AAAAA0000A1Z5";

const karnataka = "29AAAAA0000A1Z5";

const gstinHint = "15 letters and digits.";

const savedMessage = "The company's GST number is saved.";

const lettersStay =
  "The LUTs on this page stay when the number changes. Change or delete each one that was given for the old number.";

test.describe("the company's GST number", { lock: companyGstLock }, () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("is entered once, refusing what is no GST number, and gives the company its State", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const registration = new GstRegistrationPage(page);
        const letters = new LettersOfUndertaking(page);
        await resetCompanyGst(api);

        await page.goto("/");
        await shell.waitUntilInteractive();
        await shell.openNavigation();
        await shell.navigationLink("GST registration").click();
        await expect(page).toHaveURL((url) => url.pathname === gstRegistrationPath);
        await expect(registration.heading).toHaveText("GST registration");
        await expect(page).toHaveTitle("GST registration · ERP-AI-Pro");
        await registration.waitUntilInteractive();
        await expect(registration.missing).toHaveText(
          "The company's GST number is not entered yet.Until it is entered, the ERP cannot tell which GST an invoice carries.",
        );
        await expect(letters.needNumber).toHaveText(
          "An LUT belongs to a GST number, and the company's is not entered yet.",
        );
        await expect(letters.addButton).toHaveCount(0);
        await capture("gst-registration-missing");

        await expect(registration.changeButton).toHaveText("Enter the GST number");
        await registration.changeButton.click();
        await expect(registration.dialog).toMatchAriaSnapshot(`
          - dialog "Enter the GST number":
            - heading "Enter the GST number" [level=2]
            - paragraph: The company's own GST number. Its first two digits name the company's State.
            - group:
              - text: GST number (GSTIN)
              - textbox "GST number (GSTIN)" [required]
              - paragraph: 15 letters and digits.
            - button "Cancel"
            - button "Save"
            - button "Close"
        `);
        await registration.save.click();
        await expect(registration.gstin).toHaveAccessibleDescription(`${gstinHint} Enter the GSTIN.`);
        await registration.gstin.fill("27aaaaa");
        await expect(registration.gstin).toHaveValue("27AAAAA");
        await expect(registration.gstin).toHaveAccessibleDescription(
          `${gstinHint} Enter a 15-character GSTIN: two digits, then 13 letters or digits.`,
        );
        await capture("gst-number-malformed", registration.dialog);

        await registration.gstin.fill("99AAAAA0000A1Z5");
        await registration.save.click();
        await expect(registration.gstin).toHaveAccessibleDescription(
          `${gstinHint} The first two digits of the GSTIN are the GST code of no State or Union Territory today.`,
        );
        await expect(registration.summary).toBeVisible();

        await registration.gstin.fill(maharashtra.toLowerCase());
        await registration.saved(() => registration.save.click());
        await expect(shell.toast(savedMessage)).toBeVisible();
        await expect(registration.dialog).toBeHidden();
        await expect(registration.number).toMatchAriaSnapshot(`
          - term: GST number
          - definition: ${maharashtra}
          - term: State
          - definition: Maharashtra (27)
        `);
        await expect(registration.changeButton).toHaveText("Change the GST number");
        await expect(registration.changeButton).toBeFocused();
        await expect(letters.needNumber).toHaveCount(0);
        await expect(letters.addButton).toBeVisible();
      });

      test("changes from the number the page shows, and the LUTs stay as its dialog says", async ({
        page,
        api,
        capture,
      }) => {
        const shell = new AppShell(page);
        const registration = new GstRegistrationPage(page);
        const letters = new LettersOfUndertaking(page);
        await resetCompanyGst(api);
        await enterCompanyGstin(api, maharashtra);
        await enterLetter(api, financialYear(), "AD270326000000A");

        await registration.goto();
        await capture("gst-registration");
        await registration.changeButton.click();
        await expect(registration.gstin).toHaveValue(maharashtra);
        await expect(registration.dialog).toContainText(lettersStay);
        await expect(registration.gstin).toHaveAccessibleDescription(`${gstinHint} ${lettersStay}`);
        await capture("gst-number-change", registration.dialog);
        await registration.gstin.fill(rajasthan);
        await registration.saved(() => registration.save.click());
        await expect(shell.toast(savedMessage)).toBeVisible();
        await expect(registration.number.getByRole("definition")).toHaveText([rajasthan, "Rajasthan (08)"]);
        await expect(letters.numberOf(financialYear())).toHaveText("AD270326000000A");
      });
    });
  }

  test("keeps the number someone else entered or changed after the page was loaded", async ({
    page,
    api,
  }) => {
    const registration = new GstRegistrationPage(page);
    await resetCompanyGst(api);
    await registration.goto();
    const entered = await enterCompanyGstin(api, maharashtra);

    await registration.changeButton.click();
    await registration.gstin.fill(karnataka);
    await registration.save.click();
    await expect(registration.summary).toContainText(
      "Someone else entered the company's GST number after the page was loaded. Reload the page to see it.",
    );
    await expect(registration.gstin).toHaveValue(karnataka);

    await registration.goto();
    await expect(registration.number.getByRole("definition").first()).toHaveText(maharashtra);
    await changeCompanyGstin(api, rajasthan, entered.version);

    await registration.changeButton.click();
    await registration.gstin.fill(karnataka);
    await registration.save.click();
    await expect(registration.summary).toContainText(
      "Someone else changed the company's GST number after the page was loaded. Reload the page, then try again.",
    );
    await expect(registration.gstin).toHaveValue(karnataka);

    await registration.goto();
    await expect(registration.number.getByRole("definition").first()).toHaveText(rajasthan);
  });

  test("is entered with the keyboard alone, and its dialog stays open while it saves", async ({
    page,
    api,
  }) => {
    const shell = new AppShell(page);
    const registration = new GstRegistrationPage(page);
    await resetCompanyGst(api);
    await registration.goto();

    await registration.changeButton.focus();
    await page.keyboard.press("Enter");
    await expect(registration.gstin).toBeFocused();
    await page.keyboard.type(maharashtra);
    const release = await holdServerFunctionCalls(page, gstRegistrationPath);
    await page.keyboard.press("Enter");
    await expect(registration.save).toHaveAttribute("aria-busy", "true");
    await triesToCloseWhileSaving(page, registration.dialog, [registration.cancel, registration.close]);
    release();
    await expect(shell.toast(savedMessage)).toBeVisible();
    await expect(registration.dialog).toBeHidden();
    await expect(registration.changeButton).toBeFocused();
  });
});
