import type { ClientKind, ClientStatus } from "@dewiride/erp-api-client";

const kindLabels: Readonly<Record<ClientKind, string>> = {
  registered: "In India, with a GST number",
  unregistered: "In India, no GST number",
  specialEconomicZone: "SEZ unit or developer",
  overseas: "Outside India",
};

const statusLabels: Readonly<Record<ClientStatus, string>> = { active: "Active", inactive: "Inactive" };

export const notRecorded = "—";

export function kindLabel(kind: ClientKind): string {
  return kindLabels[kind];
}

export function statusLabel(status: ClientStatus): string {
  return statusLabels[status];
}

export function paymentDaysText(days: number): string {
  if (days === 0) return "On the invoice date";
  return days === 1 ? "1 day" : `${days} days`;
}

export function paymentDueText(days: number): string {
  return days === 0 ? paymentDaysText(days) : `${paymentDaysText(days)} after the invoice date`;
}
