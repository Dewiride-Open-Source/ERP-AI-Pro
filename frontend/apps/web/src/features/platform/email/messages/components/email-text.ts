import type { EmailDelivery } from "@dewiride/erp-api-client";

import { formatDateTimeIst } from "@/shared/format/dates";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import type { FailedFormState, InvalidFormState } from "@/shared/forms/state/form-state";

export type EmailStage = "leaving" | "retrying" | "sent" | "failed";

export interface EmailProgress {
  readonly stage: EmailStage;
  readonly nextTryAt: Date | undefined;
}

export interface NamedEmail {
  readonly subject: string;
  readonly recipients: readonly { readonly name: string }[];
}

export type EmailActionRefusal = {
  readonly done: false;
  readonly message: string;
  readonly reference?: string | undefined;
};

export type EmailActionOutcome = { readonly done: true; readonly message: string } | EmailActionRefusal;

const deliveryDescriptions: Readonly<Record<EmailDelivery, string>> = {
  microsoft365: "Microsoft 365 sends the ERP's emails. Replies to them are not read.",
  folder:
    "This ERP sends no email. It writes each one as a file into the folder below, and a mail program opens the file.",
  none: "This ERP is not set up to send emails, so nobody gets one.",
};

const stageLabels: Readonly<Record<EmailStage, string>> = {
  leaving: "Waiting",
  retrying: "Waiting",
  sent: "Sent",
  failed: "Could not be sent",
};

const actionLabels: Readonly<Partial<Record<EmailStage, string>>> = {
  retrying: "Try now",
  failed: "Send again",
};

export const notSent = "Not sent";

export const emailSentAgain = "The email is being sent again.";

export const emailOutOfDate = "This page is out of date. Reload the page, then try again.";

export const testEmailProblemMessages: ProblemMessages = {
  "email.recipient-invalid":
    "Your work email is not a valid email address, so a test email has nowhere to go. It comes from Microsoft Entra each time you sign in, so it is corrected there.",
};

export const sendAgainProblemMessages: ProblemMessages = {
  "email.not-resendable":
    "This email has been sent or is being sent by now. Reload the page to see where it stands.",
  "email.not-found": "This email is no longer recorded. Reload the page to see the emails there are now.",
};

export function deliveryDescription(delivery: EmailDelivery): string {
  return deliveryDescriptions[delivery];
}

export function stageLabel(stage: EmailStage): string {
  return stageLabels[stage];
}

export function stageDetail({ stage, nextTryAt }: EmailProgress): string | undefined {
  if (stage === "leaving") return "Leaves in a moment";
  if (stage === "retrying" && nextTryAt !== undefined)
    return `Tries again at ${formatDateTimeIst(nextTryAt)}`;
  return undefined;
}

// These failures are the ERP's own, and their messages are written for the server's log, so the page says in its own words
// what each one means for the email.
export function problemText(code: string | undefined, message: string | undefined): string | undefined {
  switch (code) {
    case "job.lease-expired":
      return "The ERP stopped while it was sending this email.";
    case "job.timed-out":
      return "Sending this email took too long, so the ERP stopped the try.";
    case "job.exception":
      return "Something unexpected went wrong; the server's log holds the details.";
    default:
      return message;
  }
}

export function attachmentsText(count: number): string | undefined {
  if (count <= 0) return undefined;
  return count === 1 ? "1 file attached" : `${count} files attached`;
}

export function sentText(sentAt: Date | undefined): string {
  return sentAt === undefined ? notSent : formatDateTimeIst(sentAt);
}

export function sendAgainLabel(stage: EmailStage): string | undefined {
  return actionLabels[stage];
}

export function aboutEmail(words: string, { subject, recipients }: NamedEmail): string {
  const recipient = recipients[0];
  return recipient === undefined ? `${words}: ${subject}` : `${words}: ${subject}, to ${recipient.name}`;
}

export function testEmailSent(address: string): string {
  return `A test email to ${address} is waiting to leave. The list below shows what becomes of it.`;
}

// An action's request is built from what the page shows, so a request the API finds malformed means the page is out of
// date.
export function refusedOutcome(state: InvalidFormState | FailedFormState): EmailActionRefusal {
  return state.status === "failed"
    ? { done: false, message: state.message, reference: state.reference }
    : { done: false, message: emailOutOfDate };
}
