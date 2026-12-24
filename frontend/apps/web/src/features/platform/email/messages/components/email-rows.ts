import type {
  EmailDelivery,
  EmailDeliveryResponse,
  EmailResponse,
  EmailState,
} from "@dewiride/erp-api-client";

import { problemText, type EmailStage } from "./email-text.ts";

export interface Mailbox {
  readonly name: string;
  readonly address: string;
}

export interface DeliveryDetails {
  readonly delivery: EmailDelivery;
  readonly sender: Mailbox | undefined;
  readonly folder: string | undefined;
}

// A row crosses from the server to the browser, so it holds plain values only, and the words the page shows for why the
// email's latest try failed.
export interface EmailRow {
  readonly id: string;
  readonly subject: string;
  readonly attachmentCount: number;
  readonly recipients: readonly Mailbox[];
  readonly stage: EmailStage;
  readonly queuedAt: Date | undefined;
  readonly sentAt: Date | undefined;
  readonly nextTryAt: Date | undefined;
  readonly problem: string | undefined;
}

export function deliveryDetails(answer: EmailDeliveryResponse): DeliveryDetails | undefined {
  const { delivery } = answer;
  if (!delivery) return undefined;
  return {
    delivery,
    sender: mailbox(answer.senderName, answer.senderAddress),
    folder: nonEmpty(answer.folder),
  };
}

export function emailRow(email: EmailResponse): EmailRow | undefined {
  const { id, state } = email;
  if (!id || !state) return undefined;
  const nextTryAt = email.nextTryAt ?? undefined;
  const stage = stageOf(state, nextTryAt);
  return {
    id,
    subject: email.subject ?? "",
    attachmentCount: email.attachmentCount ?? 0,
    recipients: (email.recipients ?? []).flatMap(({ name, address }) => mailbox(name, address) ?? []),
    stage,
    queuedAt: email.queuedAt ?? undefined,
    sentAt: email.sentAt ?? undefined,
    nextTryAt,
    problem:
      stage === "retrying" || stage === "failed"
        ? problemText(nonEmpty(email.problemCode), nonEmpty(email.problemMessage))
        : undefined,
  };
}

export function emailRows(emails: readonly EmailResponse[]): EmailRow[] {
  return emails.flatMap((email) => emailRow(email) ?? []);
}

// An email that waits without a next try leaves in a moment, for its first try or for one a person asked for; the API still
// answers why an earlier try failed while the next one runs, which says nothing about the try under way.
function stageOf(state: EmailState, nextTryAt: Date | undefined): EmailStage {
  if (state !== "waiting") return state;
  return nextTryAt === undefined ? "leaving" : "retrying";
}

function mailbox(name: string | null | undefined, address: string | null | undefined): Mailbox | undefined {
  const known = nonEmpty(address);
  return known === undefined ? undefined : { name: nonEmpty(name) ?? known, address: known };
}

function nonEmpty(value: string | null | undefined): string | undefined {
  const text = value?.trim() ?? "";
  return text === "" ? undefined : text;
}
