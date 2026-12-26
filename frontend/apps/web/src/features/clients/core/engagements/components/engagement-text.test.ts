import assert from "node:assert/strict";
import { test } from "node:test";

import { apiDateOf } from "@/shared/api/dates/date-only";

import {
  agreedAmountText,
  amountsInText,
  cannotSignInText,
  datesText,
  rateText,
  reminderText,
} from "./engagement-text.ts";

test("agreedAmountText_EachWayOfBilling_SaysWhatTheAmountIs", () => {
  assert.equal(agreedAmountText({ billing: "timeWorked", amount: null, currency: "INR" }), "By its rates");
  assert.equal(agreedAmountText({ billing: "fixedPrice", amount: 500000, currency: "INR" }), "₹5,00,000.00");
  assert.equal(
    agreedAmountText({ billing: "monthly", amount: 50000, currency: "INR" }),
    "₹50,000.00 a month",
  );
  assert.equal(
    agreedAmountText({ billing: "milestones", amount: 800000.5, currency: "INR" }),
    "₹8,00,000.50 in all",
  );
});

test("agreedAmountText_AnAmountThatIsMissing_IsLeftOut", () => {
  assert.equal(agreedAmountText({ billing: "fixedPrice", amount: null, currency: "INR" }), undefined);
  assert.equal(agreedAmountText({ billing: "fixedPrice", amount: 1, currency: null }), undefined);
});

test("rateText_ARate_NamesItsUnit", () => {
  assert.equal(rateText(1500, "INR", "hour"), "₹1,500.00 per hour");
  assert.equal(rateText(12000, "INR", "day"), "₹12,000.00 per day");
});

test("datesText_AContractWithAndWithoutAnEnd_NamesItsDays", () => {
  assert.equal(datesText("2026-04-01", "2027-03-31"), "01-04-2026 to 31-03-2027");
  assert.equal(datesText("2026-04-01", undefined), "From 01-04-2026");
  assert.equal(datesText(undefined, undefined), undefined);
});

test("reminderText_EveryChoice_SaysWhenTheEmailGoes", () => {
  assert.equal(reminderText(30, true), "30 days before the last day");
  assert.equal(reminderText(1, true), "1 day before the last day");
  assert.equal(reminderText(0, true), "On the last day");
  assert.equal(reminderText(30, false), "30 days before the last day, once the contract has one");
  assert.equal(reminderText(null, true), "No email");
});

test("cannotSignInText_AnEmailStillToCome_SaysThatTheAdministratorsGetIt", () => {
  const contract = { state: "running", endsOn: apiDateOf("2027-03-31"), reminderDays: 30 } as const;
  const toTheAdministrators =
    "Cannot sign in to the ERP, so every administrator gets the email before the end.";

  assert.equal(cannotSignInText(contract, false), toTheAdministrators);
  assert.equal(
    cannotSignInText(contract, true),
    `${toTheAdministrators} Choose somebody else with Edit details.`,
  );
  assert.equal(cannotSignInText({ ...contract, state: "notStarted" }, false), toTheAdministrators);
});

test("cannotSignInText_NoEmailToCome_LeavesTheAdministratorsOut", () => {
  const contract = { state: "running", endsOn: apiDateOf("2027-03-31"), reminderDays: 30 } as const;

  for (const withoutAnEmail of [
    { ...contract, endsOn: null },
    { ...contract, reminderDays: null },
  ]) {
    assert.equal(
      cannotSignInText(withoutAnEmail, true),
      "Cannot sign in to the ERP. Choose somebody else with Edit details.",
    );
  }
  assert.equal(cannotSignInText({ ...contract, state: "ended" }, true), "Cannot sign in to the ERP.");
});

test("amountsInText_RupeesAndAnotherCurrency_AreNamed", () => {
  assert.equal(amountsInText("INR"), "Amounts are in rupees.");
  assert.equal(amountsInText("AED"), "Amounts are in AED.");
});
