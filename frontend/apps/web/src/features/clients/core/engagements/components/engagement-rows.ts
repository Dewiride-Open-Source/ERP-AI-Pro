import type { EngagementState, EngagementSummaryResponse } from "@dewiride/erp-api-client";

import { isoDateOf } from "@/shared/api/dates/date-only";
import type { SearchedListColumn, SearchKeys } from "@/shared/lists/searched/searched-list-view";

import { notRecorded } from "../../clients/components/client-text.ts";

import { agreedAmountText, billingLabel, datesText, nobodyResponsible } from "./engagement-text.ts";

export interface EngagementRow {
  readonly id: string;
  readonly name: string;
  readonly billing: string;
  readonly amount: string;
  readonly dates: string;
  readonly state: EngagementState | undefined;
  readonly responsible: string;
}

export const engagementsPerPage = 10;

export const engagementsSearch = {
  label: "Contract or person responsible",
  advice: "Search by other words from the name of the contract or of the person responsible.",
} as const;

export const engagementColumns: readonly SearchedListColumn[] = [
  { id: "name", header: "Contract", title: true },
  { id: "state", header: "State" },
  { id: "billing", header: "Billed by" },
  { id: "amount", header: "Amount" },
  { id: "dates", header: "Dates" },
  { id: "responsible", header: "Person responsible" },
];

export function engagementRows(engagements: readonly EngagementSummaryResponse[]): EngagementRow[] {
  return engagements.flatMap((engagement) =>
    engagement.id && engagement.name
      ? [
          {
            id: engagement.id,
            name: engagement.name,
            billing: engagement.billing ? billingLabel(engagement.billing) : notRecorded,
            amount: agreedAmountText(engagement) ?? notRecorded,
            dates: datesText(isoDateOf(engagement.startsOn), isoDateOf(engagement.endsOn)) ?? notRecorded,
            state: engagement.state ?? undefined,
            responsible: engagement.responsibleName ?? nobodyResponsible,
          },
        ]
      : [],
  );
}

export function engagementSearchKeys({ name, responsible }: EngagementRow): SearchKeys {
  return { code: responsible, name };
}
