"use client";

import type { EngagementBilling } from "@dewiride/erp-api-client";
import { Controller, useFormContext } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import { billingLabel } from "../../engagements/components/engagement-text";
import { ChoiceCards, type ChoiceCard } from "../../entry/components/choice-cards";
import { billings, type EngagementValues } from "../forms/engagement.schema";

const hints: Readonly<Record<EngagementBilling, string>> = {
  timeWorked: "Each designation has its rate, per hour or per day.",
  fixedPrice: "One price for all of the work.",
  monthly: "The same amount every month.",
  milestones: "An amount for each part, once it is reached.",
};

const choices: readonly ChoiceCard<EngagementBilling>[] = billings.map((billing) => ({
  value: billing,
  label: billingLabel(billing),
  hint: hints[billing],
}));

// Each way of billing has amounts of its own, so what the rules said of one way's amounts goes once another is chosen.
export function BillingField({ id }: { id: string }) {
  const { control, clearErrors } = useFormContext<EngagementValues>();

  return (
    <Controller
      control={control}
      name="billing"
      render={({ field, fieldState }) => (
        <ChoiceCards
          id={id}
          legend="Billed by"
          choices={choices}
          value={field.value}
          errors={fieldErrorMessages(fieldState.error)}
          onChoose={(billing) => {
            field.onChange(billing);
            clearErrors(["amount", "rates", "milestones"]);
          }}
          onBlur={field.onBlur}
          fieldRef={field.ref}
          testId="engagement-billing"
        />
      )}
    />
  );
}
