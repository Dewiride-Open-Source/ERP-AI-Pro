import type { ClientKind, ClientResponse, ClientStatus } from "@dewiride/erp-api-client";

export interface ClientRow {
  readonly id: string;
  readonly legalName: string;
  readonly tradeName: string | undefined;
  readonly kind: ClientKind | undefined;
  readonly gstin: string | undefined;
  readonly place: string | undefined;
  readonly paymentDays: number | undefined;
  readonly status: ClientStatus | undefined;
}

export function clientRows(clients: readonly ClientResponse[]): ClientRow[] {
  return clients.flatMap((client) =>
    client.id && client.legalName
      ? [
          {
            id: client.id,
            legalName: client.legalName,
            tradeName: client.tradeName ?? undefined,
            kind: client.kind ?? undefined,
            gstin: client.gstin ?? undefined,
            place: placeOf(client),
            paymentDays: client.paymentDays ?? undefined,
            status: client.status ?? undefined,
          },
        ]
      : [],
  );
}

// A client in India is placed by its State and one outside India by its country, each by its code when it has no name today.
export function placeOf({
  stateCode,
  stateName,
  countryCode,
  countryName,
}: Pick<ClientResponse, "stateCode" | "stateName" | "countryCode" | "countryName">): string | undefined {
  if (stateCode) return stateName ?? stateCode;
  return countryName ?? countryCode ?? undefined;
}
