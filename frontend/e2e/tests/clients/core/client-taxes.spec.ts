import {
  addClient,
  clientApi,
  clientsCoreApi,
  overseasClient,
  readClient,
  registeredClient,
  removeClients,
  setClientStatus,
  uniqueGstin,
  type ClientToAdd,
} from "../../../fixtures/records/client-records";
import {
  companyGstLock,
  enterCompanyGstin,
  enterLetter,
  financialYear,
  resetCompanyGst,
} from "../../../fixtures/records/company-gst";
import { assignRoles, uniquePrefix } from "../../../fixtures/records/person-records";
import { triesToCloseWhileSaving } from "../../../fixtures/saving-dialogs";
import { holdServerFunctionCalls } from "../../../fixtures/server-functions";
import { expect, pressArrowUntilChecked, test, themes, type SignedInApi } from "../../../fixtures/test";
import { ClientTaxes } from "../../../pages/clients/core/client-taxes.page";
import { ClientPage } from "../../../pages/clients/core/client.page";
import { clientPath } from "../../../pages/clients/core/clients.page";
import { gstRegistrationPath } from "../../../pages/finance/core/gst-registration.page";
import { AppShell } from "../../../pages/shared/layout/app-shell.page";

const companyNumber = "27AAAAA0000A1Z5";

const thisYear = financialYear();

const savedMessage = "The tax this client holds back is saved.";

type Deduction = "technicalServices" | "professionalServices" | "contractWork";

type DeductionTerms = {
  readonly taxDeduction: Deduction;
  readonly rate: number;
  readonly provision: string;
  readonly limits: readonly {
    readonly measure: "singlePayment" | "paymentsOfTheYear";
    readonly amount: number;
  }[];
};

const wholeRupees = new Intl.NumberFormat("en-IN", {
  style: "currency",
  currency: "INR",
  maximumFractionDigits: 0,
});

// The page answers for today, and the law can give a later day other rates and limits, so a test reads those of its own day.
async function termsToday(api: SignedInApi, deduction: Deduction): Promise<DeductionTerms> {
  const response = await api.get(`${clientsCoreApi}/tax-deductions`);
  expect(response.status(), "the deductions of today").toBe(200);
  const { deductions } = (await response.json()) as { deductions: readonly DeductionTerms[] };
  const terms = deductions.find((listed) => listed.taxDeduction === deduction);
  if (terms === undefined) throw new Error(`The API lists no terms of ${deduction} today.`);
  return terms;
}

function limitOf(
  { taxDeduction, limits }: DeductionTerms,
  measure: "singlePayment" | "paymentsOfTheYear",
): string {
  const limit = limits.find((listed) => listed.measure === measure);
  if (limit === undefined) throw new Error(`${taxDeduction} has no limit for ${measure} today.`);
  return wholeRupees.format(limit.amount);
}

function inMaharashtra(legalName: string): ClientToAdd {
  return registeredClient(legalName, { gstin: uniqueGstin("27"), city: "Pune", postalCode: "411001" });
}

function specialEconomicZone(legalName: string): ClientToAdd {
  return { ...inMaharashtra(legalName), kind: "specialEconomicZone" };
}

test.describe("the GST on invoices to a client", { lock: companyGstLock }, () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("follows the States of the client and the company, and the LUT for SEZ and outside India", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const taxes = new ClientTaxes(page);
        const prefix = uniquePrefix("taxes");
        await resetCompanyGst(api);
        try {
          const near = await addClient(api, inMaharashtra(`${prefix} Near`));
          const far = await addClient(api, registeredClient(`${prefix} Far`));
          const zone = await addClient(api, specialEconomicZone(`${prefix} Zone`));
          const abroad = await addClient(api, overseasClient(`${prefix} Abroad`));

          await clientPage.goto(near.id);
          await expect(taxes.heading).toBeVisible();
          await expect(taxes.gst).toContainText(
            "The company's GST number is not entered yet, so the ERP cannot tell which GST an invoice to this client carries.",
          );
          await expect(taxes.treatment).toHaveCount(0);
          await capture("client-taxes-without-the-company-number", taxes.card);
          await taxes.registrationLink.click();
          await expect(page).toHaveURL((url) => url.pathname === gstRegistrationPath);
          await shell.waitUntilLoaded();

          await enterCompanyGstin(api, companyNumber);
          await clientPage.goto(near.id);
          await expect(taxes.treatment).toHaveText("CGST and SGST");
          await expect(taxes.gst).toContainText("This client and the company are both in Maharashtra.");

          await clientPage.goto(far.id);
          await expect(taxes.treatment).toHaveText("IGST");
          await expect(taxes.gst).toContainText("This client is in Karnataka, the company in Maharashtra.");
          await expect(taxes.letterMissing).toHaveCount(0);

          await clientPage.goto(zone.id);
          await expect(taxes.treatment).toHaveText("IGST");
          await expect(taxes.letterMissing).toHaveText(
            `The company has no LUT for ${thisYear}. With one, invoices to this client go without GST.`,
          );
          await capture("client-taxes-without-an-lut", taxes.card);

          await enterLetter(api, thisYear, "AD270326000000A");
          await clientPage.goto(zone.id);
          await expect(taxes.treatment).toHaveText("No GST");
          await expect(taxes.gst).toContainText(
            `Invoices to SEZ units and developers go without GST under the company's LUT for ${thisYear}.`,
          );
          await expect(taxes.letterMissing).toHaveCount(0);

          await clientPage.goto(abroad.id);
          await expect(taxes.treatment).toHaveText("No GST");
          await expect(taxes.gst).toContainText(
            `Invoices to clients outside India go without GST under the company's LUT for ${thisYear}.`,
          );
          await expect(taxes.deduction, "a client outside India holds back no Indian tax").toHaveCount(0);
          await capture("client-taxes-outside-india", taxes.card);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }
});

test.describe("the tax a client holds back", { lock: companyGstLock }, () => {
  test.use({ persona: "administrator" });

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("is chosen among four, with today's rate, the law and up to where nothing is held back", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const clientPage = new ClientPage(page);
        const taxes = new ClientTaxes(page);
        const prefix = uniquePrefix("taxes");
        await resetCompanyGst(api);
        await enterCompanyGstin(api, "27AAACA0000A1Z5");
        const technical = await termsToday(api, "technicalServices");
        const professional = await termsToday(api, "professionalServices");
        const contract = await termsToday(api, "contractWork");
        try {
          const { id } = await addClient(api, inMaharashtra(`${prefix} Private Limited`));

          await clientPage.goto(id);
          await expect(taxes.chosen).toHaveText("Not chosen yet");
          await expect(taxes.changeButton).toHaveText("Choose");
          await taxes.changeButton.click();
          await expect(taxes.dialog).toMatchAriaSnapshot(`
            - dialog "Tax this client holds back (TDS)":
              - heading "Tax this client holds back (TDS)" [level=2]
              - paragraph: The client pays this part of each payment to the government in the company's name. The kind of work decides how much it is.
              - group "This client holds back tax for":
                - text: This client holds back tax for
                - radiogroup "This client holds back tax for" [required]:
                  - group:
                    - radio "Technical services"
                    - text: Technical services
                    - paragraph: ${technical.rate}% today. Managerial, technical or consultancy work.
                  - group:
                    - radio "Professional services"
                    - text: Professional services
                    - paragraph: ${professional.rate}% today. The work of a profession, such as law, accountancy, engineering or architecture.
                  - group:
                    - radio "Work under a contract"
                    - text: Work under a contract
                    - paragraph: ${contract.rate}% today. Work done under a contract, the supply of labour included.
                  - group:
                    - radio "Nothing"
                    - text: Nothing
                    - paragraph: This client pays every invoice in full.
              - button "Cancel"
              - button "Save"
              - button "Close"
          `);
          await taxes.save.click();
          await expect(taxes.choice("Technical services")).toBeFocused();
          await expect(taxes.dialog).toContainText("Choose what this client holds back tax for.");
          await capture("client-deduction-unanswered", taxes.dialog);

          await taxes.choice("Professional services").click();
          await taxes.saved(id, () => taxes.save.click());
          await expect(shell.toast(savedMessage)).toBeVisible();
          await expect(taxes.chosen).toHaveText(`Professional services, ${professional.rate}%`);
          await expect(taxes.deduction).toContainText(
            `Nothing is held back while the payments of a financial year are ${limitOf(professional, "paymentsOfTheYear")} or less in all.`,
          );
          await expect(taxes.deduction).toContainText(professional.provision);
          await expect(taxes.changeButton).toHaveText("Change");
          await expect(taxes.changeButton).toBeFocused();
          await capture("client-taxes", taxes.card);

          await taxes.changeButton.click();
          await expect(taxes.choice("Professional services")).toBeChecked();
          await taxes.choice("Work under a contract").click();
          await taxes.saved(id, () => taxes.save.click());
          await expect(taxes.chosen).toHaveText(`Work under a contract, ${contract.rate}%`);
          await expect(taxes.deduction).toContainText(
            `Nothing is held back while no single payment is over ${limitOf(contract, "singlePayment")} and the payments of a financial year are ${limitOf(contract, "paymentsOfTheYear")} or less in all.`,
          );

          await taxes.changeButton.click();
          await taxes.choice("Nothing").click();
          await taxes.saved(id, () => taxes.save.click());
          await expect(taxes.chosen).toHaveText("Nothing");
          await expect(taxes.deduction).toContainText("This client pays every invoice in full.");
          await expect(taxes.deduction).not.toContainText("Nothing is held back while");
          await expect(clientPage.history).toContainText("Tax deduction");
          await capture("client-deduction-nothing", taxes.card);
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("is chosen with the keyboard alone, and its dialog stays open while it saves", async ({
    page,
    api,
  }) => {
    test.slow();
    const shell = new AppShell(page);
    const clientPage = new ClientPage(page);
    const taxes = new ClientTaxes(page);
    const prefix = uniquePrefix("taxes");
    try {
      const { id } = await addClient(api, inMaharashtra(`${prefix} Private Limited`));
      await clientPage.goto(id);

      await taxes.changeButton.focus();
      await page.keyboard.press("Enter");
      await expect(taxes.choice("Technical services")).toBeFocused();
      await pressArrowUntilChecked(page, "ArrowDown", taxes.choice("Professional services"));
      await pressArrowUntilChecked(page, "ArrowUp", taxes.choice("Technical services"));
      await page.keyboard.press("Tab");
      await expect(taxes.cancel).toBeFocused();
      await page.keyboard.press("Tab");
      await expect(taxes.save).toBeFocused();
      const release = await holdServerFunctionCalls(page, clientPath(id));
      await page.keyboard.press("Enter");
      await expect(taxes.save).toHaveAttribute("aria-busy", "true");
      await triesToCloseWhileSaving(page, taxes.dialog, [taxes.cancel, taxes.close]);
      release();
      await expect(shell.toast(savedMessage)).toBeVisible();
      const { rate } = await termsToday(api, "technicalServices");
      await expect(taxes.chosen).toHaveText(`Technical services, ${rate}%`);
      await expect(taxes.changeButton).toBeFocused();
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("is not saved over what someone else did to the client after the page was loaded", async ({
    page,
    api,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const taxes = new ClientTaxes(page);
    const prefix = uniquePrefix("taxes");
    try {
      const client = await addClient(api, inMaharashtra(`${prefix} Private Limited`));
      await clientPage.goto(client.id);
      const inactive = await setClientStatus(api, client, "inactive");

      await taxes.changeButton.click();
      await taxes.choice("Nothing").click();
      await taxes.save.click();
      await expect(taxes.summary).toContainText(
        "Someone else changed this client after the page was loaded. Reload the page, then try again.",
      );
      await expect(taxes.choice("Nothing")).toBeChecked();
      expect(await readClient(api, client.id), "the client after the refusal").toEqual(inactive);

      expect((await api.delete(clientApi(client.id))).status(), "the removal of the client").toBe(204);
      await taxes.save.click();
      await expect(taxes.summary).toContainText("This client no longer exists.");
    } finally {
      await removeClients(api, prefix);
    }
  });
});

test.describe("the taxes of a client for each role", { lock: companyGstLock }, () => {
  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("a finance person chooses what the client holds back", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const clientPage = new ClientPage(page);
        const taxes = new ClientTaxes(page);
        const prefix = uniquePrefix("taxes");
        await assignRoles(request, person, ["finance"]);
        await resetCompanyGst(api);
        await enterCompanyGstin(api, companyNumber);
        try {
          const { id } = await addClient(api, inMaharashtra(`${prefix} Private Limited`));
          const { rate } = await termsToday(api, "technicalServices");

          await clientPage.goto(id);
          await expect(taxes.registrationLink).toBeVisible();
          await taxes.changeButton.click();
          await taxes.choice("Technical services").click();
          await taxes.saved(id, () => taxes.save.click());
          await expect(taxes.chosen).toHaveText(`Technical services, ${rate}%`);
          await capture("client-taxes-finance", taxes.card);
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("a manager reads them and changes nothing, in the page and in the API", async ({
        page,
        api,
        person,
        request,
        capture,
      }) => {
        test.slow();
        const clientPage = new ClientPage(page);
        const taxes = new ClientTaxes(page);
        const prefix = uniquePrefix("taxes");
        await assignRoles(request, person, ["finance"]);
        await resetCompanyGst(api);
        await enterCompanyGstin(api, companyNumber);
        try {
          const client = await addClient(api, inMaharashtra(`${prefix} Private Limited`));
          await assignRoles(request, person, ["manager"]);

          await clientPage.goto(client.id);
          await expect(taxes.treatment).toHaveText("CGST and SGST");
          await expect(taxes.chosen).toHaveText("Not chosen yet");
          await expect(taxes.card.getByRole("button")).toHaveCount(0);
          await expect(taxes.registrationLink).toBeVisible();
          await capture("client-taxes-manager", taxes.card);

          const refused = await api.put(`${clientApi(client.id)}/tax-deduction`, {
            data: { taxDeduction: "nothing", version: client.version },
          });
          expect(refused.status()).toBe(403);
          expect(await refused.json()).toMatchObject({ code: "request.forbidden" });
        } finally {
          await assignRoles(request, person, ["finance"]);
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("a finance person whose role was taken away since the page was loaded is refused", async ({
    page,
    api,
    person,
    request,
  }) => {
    test.slow();
    const clientPage = new ClientPage(page);
    const taxes = new ClientTaxes(page);
    const prefix = uniquePrefix("taxes");
    await assignRoles(request, person, ["finance"]);
    try {
      const client = await addClient(api, inMaharashtra(`${prefix} Private Limited`));
      await clientPage.goto(client.id);
      await assignRoles(request, person, ["manager"]);

      await taxes.changeButton.click();
      await taxes.choice("Technical services").click();
      await taxes.save.click();
      await expect(taxes.summary).toContainText("You do not have permission to do this.");
      expect(await readClient(api, client.id), "the client after the refusal").toEqual(client);
    } finally {
      await assignRoles(request, person, ["finance"]);
      await removeClients(api, prefix);
    }
  });
});
