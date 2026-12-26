import { expect } from "@playwright/test";
import { randomUUID } from "node:crypto";

import { dayInIndia } from "../dates";
import type { FileUpload } from "../files";
import type { SignedInApi } from "../test";

import { clientApi } from "./client-records";

export type EngagementBilling = "timeWorked" | "fixedPrice" | "monthly" | "milestones";

export type AgreedRate = {
  readonly designationId: string;
  readonly unit: "hour" | "day";
  readonly amount: number;
  readonly effectiveFrom: string;
};

export type AgreedMilestone = {
  readonly id?: string;
  readonly name: string;
  readonly amount: number;
  readonly expectedOn: string;
};

export type EngagementToAdd = {
  readonly name: string;
  readonly startsOn: string;
  readonly endsOn?: string;
  readonly billing: EngagementBilling;
  readonly amount?: number;
  readonly rates?: readonly AgreedRate[];
  readonly milestones?: readonly AgreedMilestone[];
  readonly orderNumber?: string;
  readonly orderDate?: string;
  readonly responsibleId: string;
  readonly reminderDays?: number;
};

export type AddedEngagement = {
  readonly id: string;
  readonly name: string;
  readonly startsOn: string;
  readonly endsOn: string | null;
  readonly billing: EngagementBilling;
  readonly currency: string;
  readonly amount: number | null;
  readonly rates: readonly AgreedRate[];
  readonly milestones: readonly AgreedMilestone[];
  readonly orderNumber: string | null;
  readonly orderDate: string | null;
  readonly responsibleId: string;
  readonly reminderDays: number | null;
  readonly version: string;
};

export type ListedEngagement = Pick<AddedEngagement, "id" | "name" | "startsOn" | "endsOn">;

export function engagementsApi(clientId: string): string {
  return `${clientApi(clientId)}/engagements`;
}

export function engagementApi(clientId: string, engagementId: string): string {
  return `${engagementsApi(clientId)}/${engagementId}`;
}

export function engagementFilesApi(engagementId: string): string {
  return `/api/platform/attachments/records/clients.core.engagements/${engagementId}/files`;
}

// The record of the person who is signed in, whom a new contract opens with as the one responsible.
export async function ownRecordId(api: SignedInApi): Promise<string> {
  const response = await api.get("/api/identity/users/me");
  expect(response.status(), "the person's own record").toBe(200);
  const { id } = (await response.json()) as { id?: unknown };
  expect(typeof id, "the id of the person's own record").toBe("string");
  return id as string;
}

export function fixedPriceContract(
  name: string,
  responsibleId: string,
  details: Partial<EngagementToAdd> = {},
): EngagementToAdd {
  return {
    name,
    startsOn: dayInIndia(-30),
    billing: "fixedPrice",
    amount: 150_000,
    responsibleId,
    reminderDays: 30,
    ...details,
  };
}

export async function addEngagement(
  api: SignedInApi,
  clientId: string,
  engagement: EngagementToAdd,
): Promise<AddedEngagement> {
  const response = await api.post(engagementsApi(clientId), {
    headers: { "Idempotency-Key": randomUUID() },
    data: engagement,
  });
  expect(response.status(), `the addition of ${engagement.name}`).toBe(201);
  return (await response.json()) as AddedEngagement;
}

export async function changeEngagement(
  api: SignedInApi,
  clientId: string,
  engagement: Pick<AddedEngagement, "id" | "version">,
  details: EngagementToAdd,
): Promise<AddedEngagement> {
  const response = await api.put(engagementApi(clientId, engagement.id), {
    data: { ...details, version: engagement.version },
  });
  expect(response.status(), `the change of ${details.name}`).toBe(200);
  return (await response.json()) as AddedEngagement;
}

export async function readEngagement(
  api: SignedInApi,
  clientId: string,
  engagementId: string,
): Promise<AddedEngagement> {
  const response = await api.get(engagementApi(clientId, engagementId));
  expect(response.status(), `the contract ${engagementId}`).toBe(200);
  return (await response.json()) as AddedEngagement;
}

export async function readEngagements(
  api: SignedInApi,
  clientId: string,
): Promise<readonly ListedEngagement[]> {
  const response = await api.get(`${engagementsApi(clientId)}?pageSize=100`);
  expect(response.status(), `the contracts with the client ${clientId}`).toBe(200);
  const { items } = (await response.json()) as { items?: readonly ListedEngagement[] };
  return items ?? [];
}

export async function addEngagementFile(
  api: SignedInApi,
  engagementId: string,
  file: FileUpload,
): Promise<string> {
  const response = await api.post(engagementFilesApi(engagementId), { multipart: { file } });
  expect(response.status(), `the file ${file.name}`).toBe(201);
  const { id } = (await response.json()) as { id?: unknown };
  expect(typeof id, `the id of ${file.name}`).toBe("string");
  return id as string;
}

export async function readEngagementFiles(
  api: SignedInApi,
  engagementId: string,
): Promise<readonly string[]> {
  const response = await api.get(engagementFilesApi(engagementId));
  expect(response.status(), `the files of the contract ${engagementId}`).toBe(200);
  const { items } = (await response.json()) as { items?: readonly { readonly fileName: string }[] };
  return (items ?? []).map(({ fileName }) => fileName);
}
