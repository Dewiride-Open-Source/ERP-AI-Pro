import { expect, type APIRequestContext } from "@playwright/test";
import { randomUUID } from "node:crypto";

import type { SignedInApi } from "../test";

export const emailSeedsApi = "/api/__test/email/messages";

export const emailDeliveriesApi = "/api/__test/email/deliveries";

export const emailDeliveryApi = "/api/platform/email/delivery";

export const emailMessagesApi = "/api/platform/email/messages";

export const testEmailApi = `${emailMessagesApi}/tests`;

export const testEmailSubject = "Test email from Example ERP";

export type MailServiceAnswer = "taken" | "rejected" | "senderRefused";

export type EmailSeed = {
  readonly recipientName: string;
  readonly recipientAddress: string;
  readonly subject: string;
};

export type EmailRecord = {
  readonly id: string;
  readonly subject: string;
  readonly recipients: readonly { readonly name: string; readonly address: string }[];
  readonly queuedAt: string;
  readonly state: "waiting" | "sent" | "failed";
  readonly sentAt: string | null;
  readonly nextTryAt: string | null;
  readonly problemCode: string | null;
};

export function sendEmailAgainApi(id: string): string {
  return `${emailMessagesApi}/${id}/send-again`;
}

// Every spec shares the host's database, so each test sends its emails to addresses that start with a prefix of its own and
// filters the list by it, never counting anyone else's emails.
export function emailPrefix(scenario: string): string {
  return `e2e-${scenario}-${randomUUID().slice(-12)}`;
}

// The end-to-end API host runs no job runner, so an email waits there until the test has it delivered. Neither request carries
// a session: the routes are the test host's own and take no antiforgery token.
export async function queueEmail(request: APIRequestContext, seed: EmailSeed): Promise<string> {
  const response = await request.post(emailSeedsApi, { data: seed });
  expect(response.status(), `queueing “${seed.subject}” to ${seed.recipientAddress}`).toBe(200);
  const { id } = (await response.json()) as { id?: unknown };
  expect(typeof id, `the id of the email to ${seed.recipientAddress}`).toBe("string");
  return id as string;
}

// Hands the emails that are due to an address to the mail service, which gives the answer the test names, and answers their ids.
// An email that waits for its next try is not due, so it stays as it is until someone sends it again.
export async function deliverEmails(
  request: APIRequestContext,
  recipientAddress: string,
  answer: MailServiceAnswer = "taken",
): Promise<readonly string[]> {
  const response = await request.post(emailDeliveriesApi, { data: { recipientAddress, answer } });
  expect(response.status(), `the delivery to ${recipientAddress}, ${answer}`).toBe(200);
  return ((await response.json()) as { ids: readonly string[] }).ids;
}

export async function readEmails(
  api: SignedInApi,
  text: string,
  sort = "queuedAt:desc",
): Promise<readonly EmailRecord[]> {
  const query = new URLSearchParams({
    filter: `text:contains:${encodeURIComponent(text)}`,
    sort,
    pageSize: "100",
  });
  const response = await api.get(`${emailMessagesApi}?${query.toString()}`);
  expect(response.status(), `the emails with ${text}`).toBe(200);
  return ((await response.json()) as { items?: readonly EmailRecord[] }).items ?? [];
}

export async function readEmailTo(api: SignedInApi, address: string): Promise<EmailRecord> {
  const emails = await readEmails(api, address);
  expect(emails, `the emails to ${address}`).toHaveLength(1);
  return emails[0] as EmailRecord;
}
