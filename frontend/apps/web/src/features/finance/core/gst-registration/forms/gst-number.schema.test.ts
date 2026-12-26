import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";

import { changeGstNumberSchema, changeGstNumberValues, newGstNumberSchema } from "./gst-number.schema.ts";

const version = "AAAAAAAAB9E=";

test("newGstNumberSchema_ANumberTypedInGroupsAndLowerCase_IsTidied", () => {
  assert.deepEqual(newGstNumberSchema.parse({ gstin: " 27 aaaaa 0000 a1z5 " }), { gstin: "27AAAAA0000A1Z5" });
});

test("gstNumberSchemas_WhatIsNoGstNumber_IsRefusedAtTheBox", () => {
  for (const schema of [newGstNumberSchema, changeGstNumberSchema]) {
    for (const gstin of ["", "27AAAAA0000A1Z", "AAAAAAA0000A1Z5"]) {
      const parsed = schema.safeParse({ gstin, version });

      assert.equal(parsed.success, false, gstin);
      assert.deepEqual(parsed.error?.issues[0]?.path, ["gstin"]);
    }
  }
});

test("changeGstNumberSchema_AVersionThatWasNotRead_MeansThePageIsOutOfDate", () => {
  for (const unread of ["", "A".repeat(65), undefined, null]) {
    const parsed = changeGstNumberSchema.safeParse({ gstin: "27AAAAA0000A1Z5", version: unread });

    assert.equal(parsed.error?.issues[0]?.message, formMessages.pageOutOfDate);
  }
});

test("changeGstNumberValues_ANumber_OpensWithItAndItsVersion", () => {
  const number = { gstin: "27AAAAA0000A1Z5", stateCode: "27", stateName: "Maharashtra", version };

  assert.deepEqual(changeGstNumberValues(number), { gstin: "27AAAAA0000A1Z5", version });
});
