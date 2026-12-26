import { expect } from "@playwright/test";
import { randomUUID } from "node:crypto";

import type { SignedInApi } from "../test";

import { clientApi } from "./client-records";

export type ContactPurpose = "invoices" | "work" | "agreements";

export type ContactToAdd = {
  readonly name: string;
  readonly jobTitle?: string;
  readonly contactFor?: readonly ContactPurpose[];
  readonly workEmail?: string;
  readonly phoneNumber?: string;
};

export type AddedContact = {
  readonly id: string;
  readonly name: string;
  readonly jobTitle: string | null;
  readonly contactFor: readonly ContactPurpose[];
  readonly workEmail: string | null;
  readonly phoneNumber: string | null;
  readonly version: string;
};

export function contactsApi(clientId: string): string {
  return `${clientApi(clientId)}/contacts`;
}

export function contactApi(clientId: string, contactId: string): string {
  return `${contactsApi(clientId)}/${contactId}`;
}

export async function addContact(
  api: SignedInApi,
  clientId: string,
  contact: ContactToAdd,
): Promise<AddedContact> {
  const response = await api.post(contactsApi(clientId), {
    headers: { "Idempotency-Key": randomUUID() },
    data: contact,
  });
  expect(response.status(), `the addition of ${contact.name}`).toBe(201);
  return (await response.json()) as AddedContact;
}

export async function changeContact(
  api: SignedInApi,
  clientId: string,
  contact: Pick<AddedContact, "id" | "version">,
  details: ContactToAdd,
): Promise<AddedContact> {
  const response = await api.put(contactApi(clientId, contact.id), {
    data: { ...details, version: contact.version },
  });
  expect(response.status(), `the change of ${details.name}`).toBe(200);
  return (await response.json()) as AddedContact;
}

export async function readContacts(api: SignedInApi, clientId: string): Promise<readonly AddedContact[]> {
  const response = await api.get(contactsApi(clientId));
  expect(response.status(), `the contacts of the client ${clientId}`).toBe(200);
  const { items } = (await response.json()) as { items?: readonly AddedContact[] };
  return items ?? [];
}
