import assert from "node:assert/strict";
import { test } from "node:test";

import type { EmailDelivery, EmailResponse } from "@dewiride/erp-api-client";

import { deliveryDetails, emailRow, emailRows } from "./email-rows.ts";

const queuedAt = new Date("2026-12-24T09:00:00Z");

const nextTryAt = new Date("2026-12-24T09:05:00Z");

const sentAt = new Date("2026-12-24T09:00:03Z");

const unreachable = {
  problemCode: "email.service-unavailable",
  problemMessage: "Microsoft 365 could not be reached or could not take the email.",
};

const sender = { senderName: "Example ERP", senderAddress: "erp@example.com" };

function email(values: Partial<EmailResponse>): EmailResponse {
  return {
    id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1d",
    kind: "platform.approvals.request-waiting",
    recipients: [{ name: "Asha Rao", address: "asha.rao@example.com" }],
    subject: "Priya Nair asks for your approval",
    attachmentCount: 0,
    queuedAt,
    state: "waiting",
    sentAt: null,
    nextTryAt: null,
    problemCode: null,
    problemMessage: null,
    ...values,
  };
}

test("emailRow_AnEmailThatWaitsForItsFirstTry_KeepsEachDetailAsAPlainValue", () => {
  assert.deepEqual(emailRow(email({})), {
    id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1d",
    subject: "Priya Nair asks for your approval",
    attachmentCount: 0,
    recipients: [{ name: "Asha Rao", address: "asha.rao@example.com" }],
    stage: "leaving",
    queuedAt,
    sentAt: undefined,
    nextTryAt: undefined,
    problem: undefined,
  });
});

test("emailRow_AnEmailThatWaitsForItsNextTry_IsRetryingWithTheReason", () => {
  const row = emailRow(email({ nextTryAt, ...unreachable }));

  assert.equal(row?.stage, "retrying");
  assert.equal(row?.nextTryAt, nextTryAt);
  assert.equal(row?.problem, "Microsoft 365 could not be reached or could not take the email.");
});

test("emailRow_AnEmailBeingTriedAgain_IsLeavingWithoutTheEarlierReason", () => {
  const row = emailRow(email(unreachable));

  assert.equal(row?.stage, "leaving");
  assert.equal(row?.problem, undefined);
});

test("emailRow_ASentEmail_KeepsWhenItWasSent", () => {
  const row = emailRow(email({ state: "sent", sentAt, attachmentCount: 2 }));

  assert.equal(row?.stage, "sent");
  assert.equal(row?.sentAt, sentAt);
  assert.equal(row?.attachmentCount, 2);
  assert.equal(row?.problem, undefined);
});

test("emailRow_AnEmailThatCouldNotBeSent_SaysWhy", () => {
  const rejected = {
    problemCode: "email.rejected",
    problemMessage: "Microsoft 365 did not accept this email. One of its addresses may be wrong.",
  };
  const row = emailRow(email({ state: "failed", ...rejected }));

  assert.equal(row?.stage, "failed");
  assert.equal(row?.problem, "Microsoft 365 did not accept this email. One of its addresses may be wrong.");
});

test("emailRow_AFailureOfTheErpItself_IsPutInThePagesWords", () => {
  const row = emailRow(
    email({
      state: "failed",
      problemCode: "job.lease-expired",
      problemMessage: "The attempt's lease expired.",
    }),
  );

  assert.equal(row?.problem, "The ERP stopped while it was sending this email.");
});

test("emailRow_AnEmailThatCouldNotBeSentForAReasonNotRecorded_HasNoReason", () => {
  assert.equal(emailRow(email({ state: "failed" }))?.problem, undefined);
});

test("emailRow_ARecipientWithoutAName_IsNamedByTheAddress", () => {
  const recipients = [
    { name: " ", address: "accounts@example.com" },
    { name: "Vikram Iyer", address: "vikram.iyer@example.com" },
    { name: "Nobody", address: null },
  ];

  assert.deepEqual(emailRow(email({ recipients }))?.recipients, [
    { name: "accounts@example.com", address: "accounts@example.com" },
    { name: "Vikram Iyer", address: "vikram.iyer@example.com" },
  ]);
});

test("emailRows_AnEmailWithoutAnIdOrAState_IsLeftOut", () => {
  assert.deepEqual(
    emailRows([email({ id: null }), email({ state: null }), email({ subject: "Kept" })]).map(
      (row) => row.subject,
    ),
    ["Kept"],
  );
});

test("deliveryDetails_ByMicrosoft365_NamesTheSender", () => {
  assert.deepEqual(deliveryDetails({ delivery: "microsoft365", ...sender, folder: null }), {
    delivery: "microsoft365",
    sender: { name: "Example ERP", address: "erp@example.com" },
    folder: undefined,
  });
});

test("deliveryDetails_AsFiles_NamesTheSenderAndTheFolder", () => {
  assert.deepEqual(deliveryDetails({ delivery: "folder", ...sender, folder: "/var/erp/emails" }), {
    delivery: "folder",
    sender: { name: "Example ERP", address: "erp@example.com" },
    folder: "/var/erp/emails",
  });
});

test("deliveryDetails_NotSetUp_HasNoSenderAndNoFolder", () => {
  assert.deepEqual(
    deliveryDetails({ delivery: "none", senderName: null, senderAddress: null, folder: null }),
    { delivery: "none", sender: undefined, folder: undefined },
  );
});

test("deliveryDetails_AnAnswerThatDoesNotSayHow_CannotBeRead", () => {
  const unnamed: EmailDelivery | null = null;

  assert.equal(deliveryDetails({ delivery: unnamed, ...sender }), undefined);
});
