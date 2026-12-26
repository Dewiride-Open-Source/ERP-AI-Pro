import type { EngagementBilling, EngagementRateUnit, EngagementResponse } from "@dewiride/erp-api-client";
import { compareIsoDates, formatDisplayDate, isIsoDate } from "@dewiride/erp-ui/lib/calendar-date";
import { maxAmountScale } from "@dewiride/erp-ui/lib/indian-number";
import { z } from "zod";

import { isoDateOf } from "@/shared/api/dates/date-only";
import { formMessages } from "@/shared/forms/errors/form-messages";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import {
  amountSchema,
  calendarDateSchema,
  optionalInput,
  requiredText,
} from "@/shared/forms/schemas/field-schemas";

import { clientGone } from "../../details/components/client-action-text.ts";
import { clientIdSchema, clientVersionSchema, textMaxLength } from "../../entry/forms/client.schema.ts";

export const billings: readonly EngagementBilling[] = ["timeWorked", "fixedPrice", "monthly", "milestones"];

export const rateUnits: readonly EngagementRateUnit[] = ["hour", "day"];

export const orderNumberMaxLength = 16;

export const maxReminderDays = 365;

export const maxAmountRows = 100;

const usualReminderDays = "30";

const reminderDaysMalformed = `Enter a whole number of days from 0 to ${maxReminderDays}, or leave it empty.`;

// How an amount is entered in the currency of the contract: the decimals it may have, undefined when the list of currencies
// could not be read, and what stands before it.
export interface AmountStyle {
  readonly minorUnits: number | undefined;
  readonly symbol: string;
}

const anyCurrency: AmountStyle = { minorUnits: undefined, symbol: "" };

export const engagementIdSchema = z.uuid({ error: formMessages.pageOutOfDate });

const typed = z.string({ error: formMessages.pageOutOfDate });

const record = { id: engagementIdSchema, version: clientVersionSchema };

const reminderDays = optionalInput(
  z
    .string()
    .trim()
    .regex(/^[0-9]{1,3}$/, { error: reminderDaysMalformed, abort: true })
    .transform(Number)
    .refine((days) => days <= maxReminderDays, { error: reminderDaysMalformed }),
);

const boxes = z.object({
  clientId: typed,
  name: typed,
  startsOn: typed,
  endsOn: typed,
  billing: z.enum(billings, { error: "Choose how the work is billed." }),
  amount: typed,
  rates: z.array(
    z.object({
      designationId: typed,
      unit: z.enum(rateUnits, { error: formMessages.pageOutOfDate }),
      amount: typed,
      effectiveFrom: typed,
    }),
  ),
  milestones: z.array(z.object({ milestoneId: typed, name: typed, amount: typed, expectedOn: typed })),
  orderNumber: typed,
  orderDate: typed,
  responsibleId: typed,
  reminderDays: typed,
});

const terms = {
  clientId: clientIdSchema,
  name: requiredText(textMaxLength, { required: "Enter a name for the contract." }),
  startsOn: calendarDateSchema({ required: true, requiredMessage: "Enter the first day of the contract." }),
  endsOn: calendarDateSchema({ required: false }),
  orderNumber: optionalInput(
    z
      .string()
      .trim()
      .max(orderNumberMaxLength, { error: `Use ${orderNumberMaxLength} characters or fewer.` }),
  ),
  orderDate: calendarDateSchema({ required: false }),
  responsibleId: z.uuid({ error: "Choose the person responsible." }),
  reminderDays,
};

// The boxes of another way of billing keep what was typed in them before it was changed, which is neither checked nor sent.
const amountNotAsked = typed.transform((): undefined => undefined);

const ratesNotAsked = boxes.shape.rates.transform((): undefined => undefined);

const milestonesNotAsked = boxes.shape.milestones.transform((): undefined => undefined);

function waysOfBilling(style: AmountStyle) {
  const rate = z.object({
    designationId: z.uuid({ error: "Choose the designation." }),
    unit: z.enum(rateUnits),
    amount: money(style, "Enter the rate."),
    effectiveFrom: calendarDateSchema({ required: false }),
  });
  const milestone = z.object({
    milestoneId: optionalInput(z.uuid({ error: formMessages.pageOutOfDate })),
    name: requiredText(textMaxLength, { required: "Enter the milestone's name." }),
    amount: money(style, "Enter the milestone's amount."),
    expectedOn: calendarDateSchema({ required: true, requiredMessage: "Enter the expected date." }),
  });

  return [
    z.object({
      billing: z.literal("timeWorked"),
      ...terms,
      amount: amountNotAsked,
      rates: z.array(rate).min(1).max(maxAmountRows),
      milestones: milestonesNotAsked,
    }),
    z.object({
      billing: z.literal("fixedPrice"),
      ...terms,
      amount: money(style, "Enter the price."),
      rates: ratesNotAsked,
      milestones: milestonesNotAsked,
    }),
    z.object({
      billing: z.literal("monthly"),
      ...terms,
      amount: money(style, "Enter the amount a month."),
      rates: ratesNotAsked,
      milestones: milestonesNotAsked,
    }),
    z.object({
      billing: z.literal("milestones"),
      ...terms,
      amount: amountNotAsked,
      rates: ratesNotAsked,
      milestones: z.array(milestone).min(1).max(maxAmountRows),
    }),
  ] as const;
}

// The API refuses an amount above 999,999,999,999.99 whatever the currency, and one of zero.
function money({ minorUnits = maxAmountScale, symbol }: AmountStyle, requiredMessage: string) {
  return amountSchema({
    scale: minorUnits,
    required: true,
    min: minorUnits === 0 ? "1" : `0.${"1".padStart(minorUnits, "0")}`,
    max: minorUnits === 0 ? "999999999999" : "999999999999.99",
    symbol,
    requiredMessage,
  });
}

interface BoxesToCompare {
  readonly startsOn: string;
  readonly endsOn?: string | undefined;
  readonly orderNumber?: string | undefined;
  readonly orderDate?: string | undefined;
  readonly rates?:
    readonly { readonly designationId: string; readonly effectiveFrom?: string | undefined }[] | undefined;
}

// These rules compare boxes with each other and run however many of the others are still wrong, so a person hears of all of
// them at once; a date that is not one yet is left to the rule of its own box.
function compareBoxes(
  { startsOn, endsOn, orderNumber, orderDate, rates }: BoxesToCompare,
  context: z.core.$RefinementCtx,
): void {
  const refuse = (message: string, ...path: (string | number)[]) =>
    context.addIssue({ code: "custom", path, message });
  const first = isIsoDate(startsOn) ? startsOn : undefined;
  const last = endsOn !== undefined && isIsoDate(endsOn) ? endsOn : undefined;

  if (first !== undefined && last !== undefined && compareIsoDates(last, first) < 0) {
    refuse(notBeforeTheFirstDay(first), "endsOn");
  }
  if (orderDate !== undefined && orderNumber === undefined) {
    refuse("Enter the order's number too, or leave its date empty.", "orderNumber");
  }

  const taken = new Set<string>();
  for (const [index, { designationId, effectiveFrom }] of (rates ?? []).entries()) {
    const from = effectiveFrom ?? startsOn;
    if (!isIsoDate(from)) continue;
    if (first !== undefined && compareIsoDates(from, first) < 0) {
      refuse(notBeforeTheFirstDay(first), "rates", index, "effectiveFrom");
    } else if (last !== undefined && effectiveFrom !== undefined && compareIsoDates(from, last) > 0) {
      refuse(
        `Enter a date on or before ${formatDisplayDate(last)}, the last day of the contract.`,
        "rates",
        index,
        "effectiveFrom",
      );
    }
    if (designationId === "") continue;
    const rate = `${designationId} ${from}`;
    if (taken.has(rate)) {
      refuse("This designation already has a rate from that day.", "rates", index, "effectiveFrom");
    }
    taken.add(rate);
  }
}

function notBeforeTheFirstDay(first: string): string {
  return `Enter a date on or after ${formatDisplayDate(first)}, the first day of the contract.`;
}

const always = { when: () => true };

// The Server Function, which does not know the currency, leaves its number of decimals to the API.
export function newEngagementSchema(style: AmountStyle = anyCurrency) {
  return boxes
    .pipe(z.discriminatedUnion("billing", waysOfBilling(style)))
    .superRefine((values, context) => compareBoxes(values, context), always);
}

export function changeEngagementSchema(style: AmountStyle = anyCurrency) {
  const [timeWorked, fixedPrice, monthly, milestones] = waysOfBilling(style);
  return boxes
    .extend({ id: typed, version: typed })
    .pipe(
      z.discriminatedUnion("billing", [
        timeWorked.extend(record),
        fixedPrice.extend(record),
        monthly.extend(record),
        milestones.extend(record),
      ]),
    )
    .superRefine((values, context) => compareBoxes(values, context), always);
}

export type EngagementValues = z.input<ReturnType<typeof newEngagementSchema>>;

export type EngagementDetails = z.output<ReturnType<typeof newEngagementSchema>>;

export type ChangeEngagementValues = z.input<ReturnType<typeof changeEngagementSchema>>;

export type RateValues = EngagementValues["rates"][number];

export type MilestoneValues = EngagementValues["milestones"][number];

export function emptyRate(unit: EngagementRateUnit): RateValues {
  return { designationId: "", unit, amount: "", effectiveFrom: "" };
}

export function emptyMilestone(): MilestoneValues {
  return { milestoneId: "", name: "", amount: "", expectedOn: "" };
}

export function newEngagementValues(clientId: string, responsibleId: string | undefined): EngagementValues {
  return {
    clientId,
    name: "",
    startsOn: "",
    endsOn: "",
    billing: "timeWorked",
    amount: "",
    rates: [emptyRate("hour")],
    milestones: [emptyMilestone()],
    orderNumber: "",
    orderDate: "",
    responsibleId: responsibleId ?? "",
    reminderDays: usualReminderDays,
  };
}

// A rate from the first day of the contract opens without a date, so it follows that day when the day is moved.
export function changeEngagementValues(
  clientId: string,
  engagement: EngagementResponse & { readonly id: string },
): ChangeEngagementValues {
  const startsOn = isoDateOf(engagement.startsOn) ?? "";
  const rates = (engagement.rates ?? []).map((rate): RateValues => {
    const from = isoDateOf(rate.effectiveFrom) ?? "";
    return {
      designationId: rate.designationId ?? "",
      unit: rate.unit ?? "hour",
      amount: numberText(rate.amount),
      effectiveFrom: from === startsOn ? "" : from,
    };
  });
  const milestones = (engagement.milestones ?? []).map((milestone): MilestoneValues => ({
    milestoneId: milestone.id ?? "",
    name: milestone.name ?? "",
    amount: numberText(milestone.amount),
    expectedOn: isoDateOf(milestone.expectedOn) ?? "",
  }));

  return {
    clientId,
    id: engagement.id,
    name: engagement.name ?? "",
    startsOn,
    endsOn: isoDateOf(engagement.endsOn) ?? "",
    billing: engagement.billing ?? "timeWorked",
    amount: numberText(engagement.amount),
    rates: rates.length === 0 ? [emptyRate("hour")] : rates,
    milestones: milestones.length === 0 ? [emptyMilestone()] : milestones,
    orderNumber: engagement.orderNumber ?? "",
    orderDate: isoDateOf(engagement.orderDate) ?? "",
    responsibleId: engagement.responsibleId ?? "",
    reminderDays: numberText(engagement.reminderDays),
    version: engagement.version ?? "",
  };
}

export const newEngagementProblemMessages: ProblemMessages = { "client.not-found": clientGone };

export const changeEngagementProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this contract after the page was loaded. Reload the page and make your changes again.",
  "engagement.not-found": "This contract no longer exists.",
  "client.not-found": clientGone,
};

function numberText(value: number | null | undefined): string {
  return value === null || value === undefined ? "" : String(value);
}
