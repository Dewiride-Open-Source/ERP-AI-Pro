"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { AmountInput } from "@dewiride/erp-ui/components/inputs/amount-input";
import { DateInput } from "@dewiride/erp-ui/components/pickers/date-input";
import { maxAmountScale } from "@dewiride/erp-ui/lib/indian-number";
import { Controller, useFormContext, type FieldPath } from "react-hook-form";

import { leavesGroup } from "@/shared/forms/client/field-focus";
import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import { FormTextField } from "../../entry/components/form-text-field";
import type { AmountStyle, EngagementValues } from "../forms/engagement.schema";

type EngagementBox = FieldPath<EngagementValues>;

type DateBoxName =
  "startsOn" | "endsOn" | "orderDate" | `rates.${number}.effectiveFrom` | `milestones.${number}.expectedOn`;

type AmountBoxName = "amount" | `rates.${number}.amount` | `milestones.${number}.amount`;

export type FieldIdOf = (name: EngagementBox) => string;

interface BoxTexts {
  readonly label: string;
  readonly description?: string | undefined;
  readonly required?: boolean | undefined;
  readonly fieldId: FieldIdOf;
}

export const TextBox = FormTextField<EngagementValues>;

// `recheck` names the boxes whose rules compare them with this date, which are checked again once it changes.
export function DateBox({
  name,
  label,
  description,
  required,
  min,
  max,
  recheck = [],
  fieldId,
}: BoxTexts & {
  name: DateBoxName;
  min?: string | undefined;
  max?: string | undefined;
  recheck?: readonly EngagementBox[];
}) {
  const { control } = useFormContext<EngagementValues>();

  return (
    <Controller
      control={control}
      name={name}
      rules={{ deps: [...recheck] }}
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId(name)}
          label={label}
          description={description}
          required={required}
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <div
              className="min-w-0"
              onBlur={(event) => {
                if (leavesGroup(event)) field.onBlur();
              }}
            >
              <DateInput
                {...frame}
                ref={field.ref}
                name={field.name}
                value={field.value}
                onValueChange={field.onChange}
                min={min}
                max={max}
              />
            </div>
          )}
        </FormField>
      )}
    />
  );
}

export function AmountBox({
  name,
  label,
  description,
  style,
  fieldId,
}: Omit<BoxTexts, "required"> & { name: AmountBoxName; style: AmountStyle }) {
  const { control } = useFormContext<EngagementValues>();

  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId(name)}
          label={label}
          description={description}
          required
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <AmountInput
              {...frame}
              ref={field.ref}
              name={field.name}
              value={field.value}
              onValueChange={field.onChange}
              onBlur={field.onBlur}
              symbol={style.symbol}
              scale={style.minorUnits ?? maxAmountScale}
            />
          )}
        </FormField>
      )}
    />
  );
}
