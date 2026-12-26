import type { EngagementResponse } from "@dewiride/erp-api-client";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { formatDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";
import { BriefcaseBusinessIcon, HandCoinsIcon, UserRoundCheckIcon } from "lucide-react";

import { isoDateOf, type ApiDate } from "@/shared/api/dates/date-only";
import { SearchedListTable } from "@/shared/lists/searched/searched-list-table";
import type { SearchedListRow } from "@/shared/lists/searched/searched-list-view";

import { Detail, DetailCard } from "../../details/components/detail-card";
import {
  agreedAmountText,
  billingLabel,
  cannotSignInText,
  nobodyResponsible,
  reminderText,
} from "../../engagements/components/engagement-text";

import {
  milestoneColumns,
  milestoneRows,
  milestoneTotal,
  rateColumns,
  rateRows,
} from "./engagement-amount-rows";

const amountsHeadingId = "engagement-amounts-heading";

const amountLabels = { fixedPrice: "Price", monthly: "Amount" } as const;

export function EngagementDetails({
  engagement,
  canChange,
}: {
  engagement: EngagementResponse;
  canChange: boolean;
}) {
  const { billing, endsOn } = engagement;

  return (
    <div className="grid min-w-0 gap-4 xl:grid-cols-2" data-testid="engagement-details">
      <DetailCard title="The contract" icon={BriefcaseBusinessIcon}>
        <Detail label="Starts on">{dateText(engagement.startsOn)}</Detail>
        <Detail label="Ends on">{dateText(endsOn) ?? "No end is agreed"}</Detail>
        <Detail label="Billed by">{billing ? billingLabel(billing) : undefined}</Detail>
        {billing === "fixedPrice" || billing === "monthly" ? (
          <Detail label={amountLabels[billing]}>{agreedAmountText(engagement)}</Detail>
        ) : null}
        <Detail label="Client's order number">{engagement.orderNumber}</Detail>
        <Detail label="Date of the order">{dateText(engagement.orderDate)}</Detail>
      </DetailCard>

      <DetailCard title="Who looks after it" icon={UserRoundCheckIcon} stacked>
        <Detail label="Person responsible">
          {engagement.responsibleName ?? nobodyResponsible}
          {engagement.responsibleActive === false ? (
            <span
              className="mt-1 block text-sm font-normal text-muted-foreground"
              data-testid="responsible-inactive"
            >
              {cannotSignInText(engagement, canChange)}
            </span>
          ) : null}
        </Detail>
        <Detail label="Email before the end">
          {reminderText(engagement.reminderDays, endsOn !== null && endsOn !== undefined)}
        </Detail>
      </DetailCard>

      <Amounts engagement={engagement} />
    </div>
  );
}

// A contract at a price or by the month has one amount, which stands with its dates; rates and milestones have a card of their own.
function Amounts({ engagement }: { engagement: EngagementResponse }) {
  const { billing, currency } = engagement;
  if (!currency || (billing !== "timeWorked" && billing !== "milestones")) return null;
  const byTime = billing === "timeWorked";

  return (
    <Card className="xl:col-span-2" data-testid="engagement-amounts">
      <CardHeader>
        <CardTitle>
          <h2 id={amountsHeadingId} className="flex items-center gap-2">
            <HandCoinsIcon className="size-4 text-muted-foreground" aria-hidden />
            {byTime ? "Rates" : "Milestones"}
          </h2>
        </CardTitle>
        <CardDescription>
          {byTime
            ? "What the client pays for the time of each designation, each rate until the next one of the same designation."
            : `What the client pays once each part is reached. ${milestoneTotal(engagement.milestones ?? [], currency)}`}
        </CardDescription>
      </CardHeader>
      <CardContent>
        <SearchedListTable
          labelledBy={amountsHeadingId}
          columns={byTime ? rateColumns : milestoneColumns}
          rows={
            byTime
              ? withBreakingNames(rateRows(engagement.rates ?? [], currency), "designation")
              : withBreakingNames(milestoneRows(engagement.milestones ?? [], currency), "milestone")
          }
        />
      </CardContent>
    </Card>
  );
}

// A name without a space in it breaks inside its cell instead of pushing the amounts out of the card.
function withBreakingNames(rows: readonly SearchedListRow[], name: string): SearchedListRow[] {
  return rows.map(({ id, cells }) => ({
    id,
    cells: { ...cells, [name]: <span className="wrap-anywhere">{cells[name]}</span> },
  }));
}

function dateText(date: ApiDate | null | undefined): string | undefined {
  const iso = isoDateOf(date);
  return iso === undefined ? undefined : formatDisplayDate(iso);
}
