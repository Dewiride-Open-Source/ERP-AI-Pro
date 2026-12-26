import assert from "node:assert/strict";
import { test } from "node:test";

import { formFailed, formInvalid } from "@/shared/forms/state/form-state";

import { deletion, goneFromList, pageOutOfDate, refusedOutcome, statusChange } from "./client-action-text.ts";

const name = "Meridian Textiles Private Limited";

test("statusChange_AnActiveClient_OffersToMakeItInactive", () => {
  const change = statusChange("active", name);

  assert.equal(change.to, "inactive");
  assert.equal(change.action, "Make inactive");
  assert.equal(change.title, `Make ${name} inactive?`);
  assert.equal(change.done, `${name} is inactive now.`);
});

test("statusChange_AnInactiveClient_OffersToMakeItActive", () => {
  const change = statusChange("inactive", name);

  assert.equal(change.to, "active");
  assert.equal(change.action, "Make active");
  assert.equal(change.title, `Make ${name} active again?`);
  assert.equal(change.done, `${name} is active again.`);
});

test("deletion_AClientThatIsNotInactive_PointsToMakingItInactiveInstead", () => {
  for (const status of ["active", undefined] as const) {
    assert.match(deletion(name, status).description, /make it inactive instead\.$/);
  }
});

test("deletion_AnInactiveClient_LeavesThatAdviceOut", () => {
  assert.equal(
    deletion(name, "inactive").description,
    "Delete a client that was added by mistake; it leaves the list for good, with its contacts and contracts.",
  );
});

test("goneFromList_AClientSomeoneElseDeleted_IsNamed", () => {
  assert.equal(goneFromList(name), `${name} is not in the list any more.`);
});

test("refusedOutcome_AFailure_KeepsItsMessageAndReference", () => {
  assert.deepEqual(
    refusedOutcome(formFailed("The server could not finish this.", { reference: "trace-1" })),
    {
      done: false,
      message: "The server could not finish this.",
      reference: "trace-1",
    },
  );
});

test("refusedOutcome_AMalformedRequest_MeansThePageIsOutOfDate", () => {
  assert.deepEqual(refusedOutcome(formInvalid({ fieldErrors: { status: ["The status is not known."] } })), {
    done: false,
    message: pageOutOfDate,
  });
});
