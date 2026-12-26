import type {
  EngagementBilling,
  EngagementRateUnit,
  EngagementResponse,
  EngagementState,
  EngagementSummaryResponse,
} from "@dewiride/erp-api-client";
import { formatDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";

import { formatMoney, rupees } from "@/shared/format/money";

const billingLabels: Readonly<Record<EngagementBilling, string>> = {
  timeWorked: "Time worked",
  fixedPrice: "A fixed price",
  monthly: "An amount a month",
  milestones: "Milestones",
};

const stateLabels: Readonly<Record<EngagementState, string>> = {
  notStarted: "Not started",
  running: "Running",
  ended: "Ended",
};

const unitLabels: Readonly<Record<EngagementRateUnit, string>> = { hour: "per hour", day: "per day" };

export const engagementsTitle = "Contracts";

export const engagementTitle = "Contract";

export const nobodyResponsible = "Somebody no longer in the ERP";

export const deletedDesignation = "A designation that was deleted";

export function billingLabel(billing: EngagementBilling): string {
  return billingLabels[billing];
}

export function stateLabel(state: EngagementState): string {
  return stateLabels[state];
}

export function rateText(amount: number, currency: string, unit: EngagementRateUnit): string {
  return `${formatMoney(amount, currency)} ${unitLabels[unit]}`;
}

// What the client pays, as far as the contract itself says it: one billed by the time worked has rates and no sum.
export function agreedAmountText({
  billing,
  amount,
  currency,
}: Pick<EngagementSummaryResponse, "billing" | "amount" | "currency">): string | undefined {
  if (billing === "timeWorked") return "By its rates";
  if (amount === null || amount === undefined || !currency) return undefined;
  const text = formatMoney(amount, currency);
  switch (billing) {
    case "monthly":
      return `${text} a month`;
    case "milestones":
      return `${text} in all`;
    default:
      return text;
  }
}

export function datesText(startsOn: string | undefined, endsOn: string | undefined): string | undefined {
  if (startsOn === undefined) return undefined;
  return endsOn === undefined
    ? `From ${formatDisplayDate(startsOn)}`
    : `${formatDisplayDate(startsOn)} to ${formatDisplayDate(endsOn)}`;
}

export function reminderText(days: number | null | undefined, hasEnd: boolean): string {
  if (days === null || days === undefined) return "No email";
  const when = days === 0 ? "On the last day" : `${daysText(days)} before the last day`;
  return hasEnd ? when : `${when}, once the contract has one`;
}

// Somebody who cannot sign in gets no email, so one that is still to come goes to the administrators in their place.
export function cannotSignInText(
  { state, endsOn, reminderDays }: Pick<EngagementResponse, "state" | "endsOn" | "reminderDays">,
  canChange: boolean,
): string {
  const ended = state === "ended";
  const hasEnd = endsOn !== null && endsOn !== undefined;
  const hasReminder = reminderDays !== null && reminderDays !== undefined;
  const cannotSignIn =
    hasEnd && hasReminder && !ended
      ? "Cannot sign in to the ERP, so every administrator gets the email before the end."
      : "Cannot sign in to the ERP.";
  return canChange && !ended ? `${cannotSignIn} Choose somebody else with Edit details.` : cannotSignIn;
}

export function amountsInText(currency: string): string {
  return `Amounts are in ${currency === rupees ? "rupees" : currency}.`;
}

function daysText(days: number): string {
  return days === 1 ? "1 day" : `${days} days`;
}
