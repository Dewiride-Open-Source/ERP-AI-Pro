import assert from "node:assert/strict";
import { test } from "node:test";

import { deductionHint, deductionText, gstReason, limitsText, treatmentLabel } from "./tax-text.ts";
import type { InvoiceGst } from "./taxes.ts";

const gst: InvoiceGst = {
  treatment: "integratedTax",
  companyState: "Maharashtra",
  financialYear: "2026-27",
  letterMissing: false,
};

const zeroRated: InvoiceGst = { ...gst, treatment: "zeroRated" };

test("treatmentLabel_EachTreatment_NamesTheTaxOfTheInvoice", () => {
  assert.deepEqual(
    (["centralAndStateTax", "centralAndUnionTerritoryTax", "integratedTax", "zeroRated"] as const).map(
      treatmentLabel,
    ),
    ["CGST and SGST", "CGST and UTGST", "IGST", "No GST"],
  );
});

test("gstReason_AClientInTheCompanysState_NamesTheState", () => {
  const expected = "This client and the company are both in Maharashtra.";

  assert.equal(gstReason("registered", "Maharashtra", { ...gst, treatment: "centralAndStateTax" }), expected);
  assert.equal(
    gstReason("unregistered", "Maharashtra", { ...gst, treatment: "centralAndUnionTerritoryTax" }),
    expected,
  );
});

test("gstReason_AClientInAnotherState_NamesBoth", () => {
  assert.equal(
    gstReason("registered", "Rajasthan", gst),
    "This client is in Rajasthan, the company in Maharashtra.",
  );
  assert.equal(
    gstReason("registered", undefined, gst),
    "This client is in another State, the company in Maharashtra.",
  );
});

test("gstReason_SezAndOutsideIndia_FollowsTheLutAndNeverTheState", () => {
  assert.equal(
    gstReason("specialEconomicZone", "Maharashtra", zeroRated),
    "Invoices to SEZ units and developers go without GST under the company's LUT for 2026-27.",
  );
  assert.equal(
    gstReason("overseas", "Singapore", zeroRated),
    "Invoices to clients outside India go without GST under the company's LUT for 2026-27.",
  );
  assert.equal(
    gstReason("overseas", "Singapore", { ...gst, letterMissing: true }),
    "Invoices to clients outside India carry IGST while the company has no LUT for the financial year.",
  );
});

test("deductionText_WithAndWithoutARate_NamesWhatIsHeldBack", () => {
  const terms = { provision: undefined, limits: [] };

  assert.equal(
    deductionText({ chosen: "professionalServices", rate: 10, ...terms }),
    "Professional services, 10%",
  );
  assert.equal(deductionText({ chosen: "nothing", rate: undefined, ...terms }), "Nothing");
});

test("deductionHint_ARateThatIsKnown_StandsFirst", () => {
  assert.equal(deductionHint("technicalServices", 2), "2% today. Managerial, technical or consultancy work.");
  assert.equal(deductionHint("nothing", undefined), "This client pays every invoice in full.");
});

test("limitsText_TheLimitsOfAServiceAndOfAContract_SayUpToWhereNothingIsHeldBack", () => {
  const year = { measure: "paymentsOfTheYear", amount: 50_000 } as const;

  assert.equal(
    limitsText([year]),
    "Nothing is held back while the payments of a financial year are ₹50,000 or less in all.",
  );
  assert.equal(
    limitsText([
      { measure: "singlePayment", amount: 30_000 },
      { ...year, amount: 100_000 },
    ]),
    "Nothing is held back while no single payment is over ₹30,000 and the payments of a financial year are ₹1,00,000 or less in all.",
  );
  assert.equal(limitsText([]), undefined);
});
