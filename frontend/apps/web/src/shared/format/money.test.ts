import assert from "node:assert/strict";
import { test } from "node:test";

import { currencySymbol, formatMoney, formatRupees } from "./money.ts";

test("formatRupees_Amount_UsesLakhAndCroreGroupingWithPaise", () => {
  assert.equal(formatRupees(118000), "₹1,18,000.00");
  assert.equal(formatRupees(12345678.9), "₹1,23,45,678.90");
  assert.equal(formatRupees(0.5), "₹0.50");
});

test("formatRupees_WithoutPaise_RoundsToWholeRupees", () => {
  assert.equal(formatRupees(25000, { paise: false }), "₹25,000");
  assert.equal(formatRupees(80000.4, { paise: false }), "₹80,000");
});

test("formatRupees_NegativeAmount_KeepsTheSign", () => {
  assert.equal(formatRupees(-1500), "-₹1,500.00");
});

test("formatMoney_AnyCurrency_ShowsItsSignOrCodeAndTheIndianGrouping", () => {
  const table: readonly (readonly [number, string, string])[] = [
    [125000, "INR", "₹1,25,000.00"],
    [125000.5, "USD", "$1,25,000.50"],
    [99.9, "EUR", "€99.90"],
    [1500, "JPY", "JP¥1,500"],
    [1500, "AED", "AED\u00a01,500.00"],
    [12.345, "KWD", "KWD\u00a012.345"],
  ];

  for (const [amount, currency, shown] of table) {
    assert.equal(formatMoney(amount, currency), shown);
  }
});

test("formatMoney_MoreDecimalsThanTheCurrencyShows_NeverRoundsThemAway", () => {
  assert.equal(formatMoney(0.1234, "INR"), "₹0.1234");
  assert.equal(formatMoney(1500.75, "HUF"), "HUF\u00a01,500.75");
});

test("formatMoney_APartOfAWholeInACurrencyShownWithoutDecimals_HasTwoOfThem", () => {
  assert.equal(formatMoney(1500.5, "HUF"), "HUF\u00a01,500.50");
  assert.equal(formatMoney(1500, "HUF"), "HUF\u00a01,500");
});

test("currencySymbol_Currency_IsWhatStandsBeforeItsAmounts", () => {
  assert.equal(currencySymbol("INR"), "₹");
  assert.equal(currencySymbol("USD"), "$");
  assert.equal(currencySymbol("AED"), "AED");
});
