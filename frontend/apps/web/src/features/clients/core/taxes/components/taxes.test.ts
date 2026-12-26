import assert from "node:assert/strict";
import { test } from "node:test";

import type { ClientTaxesResponse } from "@dewiride/erp-api-client";

import { clientTaxesOf, deductionOf } from "./taxes.ts";

const response: ClientTaxesResponse = {
  gst: {
    treatment: "integratedTax",
    companyStateCode: "27",
    companyStateName: "Maharashtra",
    financialYear: "2026-27",
    letterOfUndertaking: null,
    letterOfUndertakingMissing: true,
  },
  deduction: {
    taxDeduction: "contractWork",
    rate: 2,
    provision: "Income-tax Act, 2025, section 393(1) [Table: Sl. No. 6(i)]",
    limits: [
      { measure: "singlePayment", amount: 30_000 },
      { measure: "paymentsOfTheYear", amount: 100_000 },
    ],
  },
};

test("clientTaxesOf_AnAnswerWithBothTaxes_KeepsThem", () => {
  assert.deepEqual(clientTaxesOf(response), {
    gst: {
      treatment: "integratedTax",
      companyState: "Maharashtra",
      financialYear: "2026-27",
      letterMissing: true,
    },
    deduction: {
      chosen: "contractWork",
      rate: 2,
      provision: "Income-tax Act, 2025, section 393(1) [Table: Sl. No. 6(i)]",
      limits: [
        { measure: "singlePayment", amount: 30_000 },
        { measure: "paymentsOfTheYear", amount: 100_000 },
      ],
    },
  });
});

test("clientTaxesOf_TheApisNullsAsKiotaReadsThem_AreAbsent", () => {
  const absent = { gst: undefined, deduction: undefined };

  assert.deepEqual(clientTaxesOf({ gst: {}, deduction: {} }), absent);
  assert.deepEqual(clientTaxesOf({ gst: null, deduction: null }), absent);
});

test("clientTaxesOf_ACompanyStateWithoutAName_IsShownByItsCode", () => {
  const { gst } = clientTaxesOf({ ...response, gst: { ...response.gst, companyStateName: null } });

  assert.equal(gst?.companyState, "State code 27");
});

test("deductionOf_NothingHeldBack_HasNoRate", () => {
  assert.deepEqual(deductionOf({ taxDeduction: "nothing", rate: null, provision: null, limits: [] }), {
    chosen: "nothing",
    rate: undefined,
    provision: undefined,
    limits: [],
  });
});
