import assert from "node:assert/strict";
import { test } from "node:test";

import { addressLines, currencyText } from "./client-detail-text.ts";

test("addressLines_AFullAddress_EndsWithTheCityAndItsPinCode", () => {
  assert.deepEqual(
    addressLines({
      addressLine1: "14 Mill Road",
      addressLine2: "Lower Parel",
      city: "Mumbai",
      postalCode: "400013",
    }),
    ["14 Mill Road", "Lower Parel", "Mumbai 400013"],
  );
});

test("addressLines_WithoutASecondLineOrAPostalCode_LeavesThemOut", () => {
  assert.deepEqual(
    addressLines({ addressLine1: "1 Harbour Street", addressLine2: null, city: "Dubai", postalCode: null }),
    ["1 Harbour Street", "Dubai"],
  );
});

test("currencyText_Rupees_AreNamed", () => {
  assert.equal(currencyText("INR"), "Rupees (INR)");
});

test("currencyText_AnotherCurrency_IsItsCode", () => {
  assert.equal(currencyText("USD"), "USD");
  assert.equal(currencyText(null), undefined);
});
