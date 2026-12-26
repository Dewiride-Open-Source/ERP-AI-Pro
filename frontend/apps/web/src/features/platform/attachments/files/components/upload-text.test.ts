import assert from "node:assert/strict";
import { test } from "node:test";

import { limitsText, rejectionMessage } from "./upload-text.ts";

const mebibyte = 1024 * 1024;

test("limitsText_TypesAndSize_NamesEachTypeOnceAndTheLargestSize", () => {
  assert.equal(
    limitsText({ maxSizeBytes: 25 * mebibyte, contentTypes: ["application/pdf", "image/png", "text/csv"] }),
    "PDF, PNG image, CSV; up to 25 MB.",
  );
  assert.equal(
    limitsText({ maxSizeBytes: mebibyte, contentTypes: ["application/pdf", "application/pdf"] }),
    "PDF; up to 1 MB.",
  );
});

test("rejectionMessage_EachReason_SaysWhatIsWrongWithTheFile", () => {
  assert.equal(rejectionMessage("empty", mebibyte), "the file is empty.");
  assert.equal(rejectionMessage("too-large", mebibyte), "the file is larger than 1 MB.");
  assert.equal(rejectionMessage("unsupported-type", mebibyte), "files of this type cannot be uploaded.");
});
