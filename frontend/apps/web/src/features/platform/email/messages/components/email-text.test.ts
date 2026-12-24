import assert from "node:assert/strict";
import { test } from "node:test";

import { formFailed, formInvalid } from "@/shared/forms/state/form-state";

import {
  aboutEmail,
  attachmentsText,
  deliveryDescription,
  emailOutOfDate,
  problemText,
  refusedOutcome,
  sendAgainLabel,
  sendAgainProblemMessages,
  sentText,
  stageDetail,
  stageLabel,
  testEmailProblemMessages,
  testEmailSent,
} from "./email-text.ts";

const nextTryAt = new Date("2026-12-24T14:35:00Z");

test("deliveryDescription_EachWayOfSending_SaysWhatHappensToAnEmail", () => {
  assert.equal(
    deliveryDescription("microsoft365"),
    "Microsoft 365 sends the ERP's emails. Replies to them are not read.",
  );
  assert.equal(
    deliveryDescription("folder"),
    "This ERP sends no email. It writes each one as a file into the folder below, and a mail program opens the file.",
  );
  assert.equal(deliveryDescription("none"), "This ERP is not set up to send emails, so nobody gets one.");
});

test("stageLabel_EachStage_ReadsAsOneOfThreeStates", () => {
  assert.equal(stageLabel("leaving"), "Waiting");
  assert.equal(stageLabel("retrying"), "Waiting");
  assert.equal(stageLabel("sent"), "Sent");
  assert.equal(stageLabel("failed"), "Could not be sent");
});

test("stageDetail_AnEmailThatWaits_SaysWhenItLeaves", () => {
  assert.equal(stageDetail({ stage: "leaving", nextTryAt: undefined }), "Leaves in a moment");
  assert.equal(stageDetail({ stage: "retrying", nextTryAt }), "Tries again at 24 Dec 2026, 8:05 pm");
});

test("stageDetail_AnEmailThatNoLongerWaits_SaysNothingMore", () => {
  assert.equal(stageDetail({ stage: "sent", nextTryAt: undefined }), undefined);
  assert.equal(stageDetail({ stage: "failed", nextTryAt: undefined }), undefined);
});

test("problemText_AFailureOfTheErpItself_IsPutInThePagesWords", () => {
  const forTheLog = "The attempt ended without an answer.";

  assert.equal(
    problemText("job.lease-expired", forTheLog),
    "The ERP stopped while it was sending this email.",
  );
  assert.equal(
    problemText("job.timed-out", forTheLog),
    "Sending this email took too long, so the ERP stopped the try.",
  );
  assert.equal(
    problemText("job.exception", forTheLog),
    "Something unexpected went wrong; the server's log holds the details.",
  );
});

test("problemText_AnyOtherFailure_KeepsTheReasonTheApiGives", () => {
  const stopped = "An administrator stopped this email on the Background jobs page.";

  assert.equal(problemText("email.stopped", stopped), stopped);
  assert.equal(problemText(undefined, undefined), undefined);
});

test("attachmentsText_ACount_NamesTheFiles", () => {
  assert.equal(attachmentsText(0), undefined);
  assert.equal(attachmentsText(1), "1 file attached");
  assert.equal(attachmentsText(3), "3 files attached");
});

test("sentText_AnEmailNotSentYet_SaysSo", () => {
  assert.equal(sentText(undefined), "Not sent");
  assert.equal(sentText(new Date("2026-12-24T09:00:03Z")), "24 Dec 2026, 2:30 pm");
});

test("sendAgainLabel_OnlyAnEmailWhoseTryFailed_CanBeSentAgain", () => {
  assert.equal(sendAgainLabel("failed"), "Send again");
  assert.equal(sendAgainLabel("retrying"), "Try now");
  assert.equal(sendAgainLabel("leaving"), undefined);
  assert.equal(sendAgainLabel("sent"), undefined);
});

test("aboutEmail_AnEmailToSeveralPeople_NamesItsSubjectAndTheFirst", () => {
  const recipients = [{ name: "Asha Rao" }, { name: "Vikram Iyer" }];

  assert.equal(
    aboutEmail("Try now", { subject: "Your approvals today", recipients }),
    "Try now: Your approvals today, to Asha Rao",
  );
  assert.equal(
    aboutEmail("Send again", { subject: "Your approvals today", recipients: [] }),
    "Send again: Your approvals today",
  );
});

test("testEmailSent_AnAddress_IsNamed", () => {
  assert.equal(
    testEmailSent("vikram.iyer@example.com"),
    "A test email to vikram.iyer@example.com is waiting to leave. The list below shows what becomes of it.",
  );
});

test("sendAgainProblemMessages_RefusalsOfTheApi_AreWordedForThePerson", () => {
  assert.deepEqual(sendAgainProblemMessages, {
    "email.not-resendable":
      "This email has been sent or is being sent by now. Reload the page to see where it stands.",
    "email.not-found": "This email is no longer recorded. Reload the page to see the emails there are now.",
  });
});

test("testEmailProblemMessages_ARecordWithoutAValidWorkEmail_SaysWhereToCorrectIt", () => {
  assert.deepEqual(testEmailProblemMessages, {
    "email.recipient-invalid":
      "Your work email is not a valid email address, so a test email has nowhere to go. It comes from Microsoft Entra each time you sign in, so it is corrected there.",
  });
});

test("refusedOutcome_AFailedState_KeepsItsMessageAndReference", () => {
  assert.deepEqual(refusedOutcome(formFailed("Refused.", { reference: "00-abc-01" })), {
    done: false,
    message: "Refused.",
    reference: "00-abc-01",
  });
});

test("refusedOutcome_AnInvalidRequest_MeansThePageIsOutOfDate", () => {
  assert.deepEqual(refusedOutcome(formInvalid({ formErrors: [], fieldErrors: {} })), {
    done: false,
    message: emailOutOfDate,
  });
});
