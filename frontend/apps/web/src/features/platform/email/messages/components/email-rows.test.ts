import assert from "node:assert/strict";
import { test } from "node:test";

import type { EmailDelivery, EmailResponse } from "@dewiride/erp-api-client";

import { deliveryDetails, emailNews, emailRow, emailRows } from "./email-rows.ts";

const queuedAt = new Date("2026-12-24T09:00:00Z");

const nextTryAt = new Date("2026-12-24T09:05:00Z");

const sentAt = new Date("2026-12-24T09:00:03Z");

const unreachable = {
  problemCode: "email.service-unavailable",
  problemMessage: "Microsoft 365 could not be reached or could not take the email.",
};

const rejected = {
  problemCode: "email.rejected",
  problemMessage: "Microsoft 365 did not accept this email. One of its addresses may be wrong.",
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

test("emailNews_EachTryThatEnded_SaysHowInASentenceOfItsOwn", () => {
  const another = {
    id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1e",
    subject: "3 requests need your decision today",
  };
  const waiting = email({ id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1f", subject: "Printer toner" });
  const earlier = emailRows([email({}), email(another), waiting]);

  assert.equal(
    emailNews(
      earlier,
      emailRows([
        email({ state: "sent", sentAt }),
        email({ ...another, state: "failed", ...rejected }),
        email({ ...waiting, nextTryAt, ...unreachable }),
      ]),
    ),
    [
      "Sent: Priya Nair asks for your approval, to Asha Rao.",
      "Could not be sent: 3 requests need your decision today, to Asha Rao.",
      "Microsoft 365 did not accept this email. One of its addresses may be wrong.",
      "Waiting: Printer toner, to Asha Rao. Tries again at 24 Dec 2026, 2:35 pm.",
      "Microsoft 365 could not be reached or could not take the email.",
    ].join(" "),
  );
});

test("emailNews_ATryThatFailedLikeTheOneBefore_SaysWhenTheNextOneIs", () => {
  const waiting = emailRows([email({ nextTryAt, ...unreachable })]);
  const putOffAgain = email({ nextTryAt: new Date("2026-12-24T09:15:00Z"), ...unreachable });

  assert.equal(
    emailNews(waiting, emailRows([putOffAgain])),
    [
      "Waiting: Priya Nair asks for your approval, to Asha Rao. Tries again at 24 Dec 2026, 2:45 pm.",
      "Microsoft 365 could not be reached or could not take the email.",
    ].join(" "),
  );
});

test("emailNews_AnEmailBeingSentAgain_TakesTheEarlierNewsAway", () => {
  const failed = emailRows([email({ state: "failed", ...rejected })]);

  assert.equal(emailNews(failed, emailRows([email(rejected)])), "");
});

test("emailNews_ANewEmailAboutToLeave_TakesTheEarlierNewsAway", () => {
  const sent = email({ state: "sent", sentAt });
  const another = email({ id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1e" });

  assert.equal(emailNews(emailRows([sent]), emailRows([another, sent])), "");
});

test("emailNews_AnEmailThatStillWaitsForTheSameTry_IsNoNews", () => {
  const waiting = email({ nextTryAt, ...unreachable });
  const readAgain = email({ nextTryAt: new Date(nextTryAt), ...unreachable });

  assert.equal(emailNews(emailRows([waiting]), emailRows([readAgain])), undefined);
});

test("emailNews_RowsThatOnlyCameOrWent_AreNoNews", () => {
  const sent = email({ state: "sent", sentAt });
  const other = email({ id: "019b4c1d-2e3f-7a4b-8c5d-6e7f8a9b0c1e", state: "failed" });

  assert.equal(emailNews(emailRows([sent]), emailRows([sent])), undefined);
  assert.equal(emailNews(emailRows([sent]), emailRows([other, sent])), undefined);
  assert.equal(emailNews(emailRows([other, sent]), emailRows([])), undefined);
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
