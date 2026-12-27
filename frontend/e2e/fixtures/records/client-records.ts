import { expect } from "@playwright/test";
import { randomInt, randomUUID } from "node:crypto";

import type { SignedInApi } from "../test";

export const clientsCoreApi = "/api/clients/core";

export const clientsApi = `${clientsCoreApi}/clients`;

export const clientImportsApi = `${clientsApi}/imports`;

export const clientImportChecksApi = `${clientImportsApi}/check`;

export type ClientKind = "registered" | "unregistered" | "specialEconomicZone" | "overseas";

export type ClientStatus = "active" | "inactive";

export type ClientToAdd = {
  readonly kind: ClientKind;
  readonly legalName: string;
  readonly addressLine1: string;
  readonly city: string;
  readonly paymentDays: number;
  readonly gstin?: string;
  readonly tradeName?: string;
  readonly addressLine2?: string;
  readonly stateCode?: string;
  readonly postalCode?: string;
  readonly countryCode?: string;
  readonly invoiceEmail?: string;
  readonly phoneNumber?: string;
  readonly currency?: string;
  readonly tan?: string;
};

export type AddedClient = {
  readonly id: string;
  readonly kind: ClientKind;
  readonly gstin: string | null;
  readonly legalName: string;
  readonly paymentDays: number;
  readonly status: ClientStatus;
  readonly version: string;
};

const gstinCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

const removalsAtOnce = 10;

export function clientApi(id: string): string {
  return `${clientsApi}/${id}`;
}

// No two clients may have one GST number, and every project, theme and worker writes into one database, so each client gets a
// number of its own: the GST code of its State, then thirteen random letters and digits.
export function uniqueGstin(stateCode: string): string {
  const rest = Array.from({ length: 13 }, () => gstinCharacters.charAt(randomInt(gstinCharacters.length)));
  return `${stateCode}${rest.join("")}`;
}

export function registeredClient(legalName: string, details: Partial<ClientToAdd> = {}): ClientToAdd {
  return {
    kind: "registered",
    gstin: uniqueGstin("29"),
    legalName,
    addressLine1: "14 Residency Road",
    city: "Bengaluru",
    postalCode: "560025",
    paymentDays: 30,
    ...details,
  };
}

export function overseasClient(legalName: string, details: Partial<ClientToAdd> = {}): ClientToAdd {
  return {
    kind: "overseas",
    legalName,
    addressLine1: "500 Market Street",
    city: "San Francisco",
    countryCode: "US",
    currency: "USD",
    paymentDays: 45,
    ...details,
  };
}

export async function addClient(api: SignedInApi, client: ClientToAdd): Promise<AddedClient> {
  const response = await api.post(clientsApi, {
    headers: { "Idempotency-Key": randomUUID() },
    data: client,
  });
  expect(response.status(), `the addition of ${client.legalName}`).toBe(201);
  return (await response.json()) as AddedClient;
}

export async function readClient(api: SignedInApi, id: string): Promise<AddedClient> {
  const response = await api.get(clientApi(id));
  expect(response.status(), `the client ${id}`).toBe(200);
  return (await response.json()) as AddedClient;
}

export async function setClientStatus(
  api: SignedInApi,
  client: Pick<AddedClient, "id" | "version">,
  status: ClientStatus,
): Promise<AddedClient> {
  const response = await api.put(`${clientApi(client.id)}/status`, {
    data: { status, version: client.version },
  });
  expect(response.status(), `the client ${client.id} made ${status}`).toBe(200);
  return (await response.json()) as AddedClient;
}

// Every client a test adds, through the API or a form, carries the test's own prefix in its name, so the prefix finds them all.
export async function findClients(api: SignedInApi, prefix: string): Promise<readonly AddedClient[]> {
  const query = new URLSearchParams({ filter: `text:contains:${prefix}`, pageSize: "100" });
  const response = await api.get(`${clientsApi}?${query.toString()}`);
  expect(response.status(), `the clients of ${prefix}`).toBe(200);
  const { items } = (await response.json()) as { items?: readonly AddedClient[] };
  return items ?? [];
}

// The clients are found a hundred at a time, and a test of an import adds more.
export async function removeClients(api: SignedInApi, prefix: string): Promise<void> {
  for (let found = await findClients(api, prefix); found.length > 0; found = await findClients(api, prefix)) {
    for (let next = 0; next < found.length; next += removalsAtOnce) {
      await Promise.all(
        found.slice(next, next + removalsAtOnce).map(async ({ id }) => {
          const removed = await api.delete(clientApi(id));
          expect([204, 404], `the removal of the client ${id}`).toContain(removed.status());
        }),
      );
    }
  }
}
