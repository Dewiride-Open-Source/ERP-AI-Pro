import type {
  EmailDelivery,
  EmailDeliveryResponse,
  EmailResponse,
  EmailState,
} from "@dewiride/erp-api-client";

import { aboutEmail, problemText, stageDetail, stageLabel, type EmailStage } from "./email-text.ts";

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

// What became of the emails since an earlier reading, a few sentences to be read out: how each try that ended meanwhile
// ended. It is empty when a try began and none ended, as when an email is new or being sent again, and undefined when neither
// happened.
export function emailNews(earlier: readonly EmailRow[], now: readonly EmailRow[]): string | undefined {
  const before = new Map(earlier.map((email) => [email.id, email]));
  const changed = now.filter((email) => hasChanged(before.get(email.id), email));
  if (changed.length === 0) return undefined;
  return changed
    .filter(({ stage }) => stage !== "leaving")
    .map(newsOf)
    .join(" ");
}

// A row the list did not show before is news only while its email is about to leave, because paging and filtering bring rows
// whose tries ended long ago. An email put off again keeps its stage, and only the time of its next try tells.
function hasChanged(before: EmailRow | undefined, { stage, nextTryAt }: EmailRow): boolean {
  if (before === undefined) return stage === "leaving";
  return before.stage !== stage || before.nextTryAt?.getTime() !== nextTryAt?.getTime();
}

function newsOf(email: EmailRow): string {
  const detail = stageDetail(email);
  return [
    `${aboutEmail(stageLabel(email.stage), email)}.`,
    ...(detail === undefined ? [] : [`${detail}.`]),
    ...(email.problem === undefined ? [] : [email.problem]),
  ].join(" ");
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
