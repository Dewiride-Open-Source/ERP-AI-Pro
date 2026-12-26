import assert from "node:assert/strict";
import { test } from "node:test";

import { engagementDeletion } from "./engagement-action-text.ts";

const name = "Website rebuild";

test("engagementDeletion_AContractThatHasNotEnded_PointsToItsLastDayInstead", () => {
  const question = engagementDeletion(name, false);

  assert.equal(question.title, `Delete ${name}?`);
  assert.match(question.description, /When the contract is over, give it a last day instead\.$/);
  assert.equal(question.done, `Deleted ${name}.`);
});

test("engagementDeletion_AContractThatHasEnded_LeavesThatAdviceOut", () => {
  assert.equal(
    engagementDeletion(name, true).description,
    "Delete a contract that was added by mistake; it leaves the client's page for good, with its amounts and files.",
  );
});
