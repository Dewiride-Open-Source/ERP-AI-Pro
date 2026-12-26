import assert from "node:assert/strict";
import { test } from "node:test";

import { numberActionLabel, stateText } from "./gst-registration-text.ts";

test("stateText_AStateWithItsName_ShowsBoth", () => {
  assert.equal(stateText({ stateCode: "27", stateName: "Maharashtra" }), "Maharashtra (27)");
});

test("stateText_AStateWithoutAName_ShowsItsCode", () => {
  assert.equal(stateText({ stateCode: "27", stateName: undefined }), "Code 27");
});

test("numberActionLabel_BeforeAndAfterTheNumberIsEntered_SaysWhatTheButtonDoes", () => {
  const number = { gstin: "27AAAAA0000A1Z5", stateCode: "27", stateName: "Maharashtra", version: "AA==" };

  assert.equal(numberActionLabel(undefined), "Enter the GST number");
  assert.equal(numberActionLabel(number), "Change the GST number");
});
