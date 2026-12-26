import type { EngagementMilestoneResponse, EngagementRateResponse } from "@dewiride/erp-api-client";
import { formatDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";
import { maxAmountScale } from "@dewiride/erp-ui/lib/indian-number";

import { isoDateOf, type ApiDate } from "@/shared/api/dates/date-only";
import { formatMoney } from "@/shared/format/money";
import type { SearchedListColumn, SearchedListRow } from "@/shared/lists/searched/searched-list-view";

import { notRecorded } from "../../clients/components/client-text.ts";
import { deletedDesignation, rateText } from "../../engagements/components/engagement-text.ts";

export const rateColumns: readonly SearchedListColumn[] = [
  { id: "designation", header: "Designation", title: true },
  { id: "rate", header: "Rate" },
  { id: "from", header: "From" },
];

export const milestoneColumns: readonly SearchedListColumn[] = [
  { id: "milestone", header: "Milestone", title: true },
  { id: "amount", header: "Amount" },
  { id: "expected", header: "Expected on" },
];

export function rateRows(rates: readonly EngagementRateResponse[], currency: string): SearchedListRow[] {
  return rates.map(({ designationId, designationName, amount, unit, effectiveFrom }) => ({
    id: `${designationId} ${isoDateOf(effectiveFrom)}`,
    cells: {
      designation: designationName ?? deletedDesignation,
      rate: amount === null || amount === undefined || !unit ? notRecorded : rateText(amount, currency, unit),
      from: dateText(effectiveFrom),
    },
  }));
}

export function milestoneRows(
  milestones: readonly EngagementMilestoneResponse[],
  currency: string,
): SearchedListRow[] {
  return milestones.map(({ id, name, amount, expectedOn }, index) => ({
    id: id ?? String(index),
    cells: {
      milestone: name ?? notRecorded,
      amount: amount === null || amount === undefined ? notRecorded : formatMoney(amount, currency),
      expected: dateText(expectedOn),
    },
  }));
}

// The sum is taken in whole ten-thousandths, the smallest part of an amount the ERP stores, because decimals added up as
// numbers can leave a trace of a paisa behind.
export function milestoneTotal(milestones: readonly EngagementMilestoneResponse[], currency: string): string {
  const parts = 10 ** maxAmountScale;
  const total = milestones.reduce((sum, { amount }) => sum + BigInt(Math.round((amount ?? 0) * parts)), 0n);
  return `${formatMoney(Number(total) / parts, currency)} in all.`;
}

function dateText(date: ApiDate | null | undefined): string {
  const iso = isoDateOf(date);
  return iso === undefined ? notRecorded : formatDisplayDate(iso);
}
