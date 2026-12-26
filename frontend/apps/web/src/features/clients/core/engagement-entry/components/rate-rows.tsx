"use client";

import type { EngagementRateUnit } from "@dewiride/erp-api-client";
import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@dewiride/erp-ui/components/ui/select";
import { isIsoDate } from "@dewiride/erp-ui/lib/calendar-date";
import { Controller, useFieldArray, useFormContext, useWatch } from "react-hook-form";

import { DesignationPicker, type DesignationChoices } from "@/features/identity/users";
import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import {
  emptyRate,
  maxAmountRows,
  rateUnits,
  type AmountStyle,
  type EngagementValues,
} from "../forms/engagement.schema";

import { AmountRow, AmountRows } from "./amount-rows";
import { AmountBox, DateBox, type FieldIdOf } from "./engagement-boxes";

const unitNames: Readonly<Record<EngagementRateUnit, string>> = { hour: "Hour", day: "Day" };

const addButtonId = "engagement-rate-add";

type RateDate = `rates.${number}.effectiveFrom`;

export function rateDates(count: number): readonly RateDate[] {
  return Array.from({ length: count }, (_, index): RateDate => `rates.${index}.effectiveFrom`);
}

// Whether a rate's date fits depends on the other rates of its designation too, so the dates are checked again whenever a
// designation or a date changes, and after a removal when one of them was refused.
export function RateRows({
  designations,
  style,
  fieldId,
}: {
  designations: DesignationChoices;
  style: AmountStyle;
  fieldId: FieldIdOf;
}) {
  const { control, getFieldState, getValues, trigger } = useFormContext<EngagementValues>();
  const { fields, append, remove } = useFieldArray({ control, name: "rates" });
  const [startsOn, endsOn] = useWatch({ control, name: ["startsOn", "endsOn"] });
  const dates = rateDates(fields.length);
  const limits = { min: dateOrNothing(startsOn), max: dateOrNothing(endsOn) };

  const addRate = () => {
    const unit = getValues(`rates.${fields.length - 1}.unit`);
    append(emptyRate(unit), { focusName: `rates.${fields.length}.designationId` });
  };
  const removeRate = (index: number) => {
    remove(index);
    const remaining = rateDates(fields.length - 1);
    if (remaining.some((date) => getFieldState(date).invalid)) void trigger([...remaining]);
  };

  return (
    <AmountRows
      add="Add a rate"
      full={`A contract has at most ${maxAmountRows} rates.`}
      addButtonId={addButtonId}
      count={fields.length}
      onAdd={addRate}
      testId="engagement-rates"
    >
      {fields.map((row, index) => (
        <AmountRow
          key={row.id}
          title={`Rate ${index + 1}`}
          removable={fields.length > 1}
          onRemove={() => removeRate(index)}
          addButtonId={addButtonId}
          testId="engagement-rate"
        >
          <div className="grid min-w-0 gap-4 sm:grid-cols-2 xl:grid-cols-[minmax(0,2fr)_repeat(3,minmax(0,1fr))]">
            <DesignationBox index={index} choices={designations} recheck={dates} fieldId={fieldId} />
            <AmountBox name={`rates.${index}.amount`} label="Rate" style={style} fieldId={fieldId} />
            <UnitBox index={index} fieldId={fieldId} />
            <DateBox
              name={`rates.${index}.effectiveFrom`}
              label="From"
              description="Empty: from the first day."
              recheck={dates.filter((_, other) => other !== index)}
              {...limits}
              fieldId={fieldId}
            />
          </div>
        </AmountRow>
      ))}
    </AmountRows>
  );
}

function DesignationBox({
  index,
  choices,
  recheck,
  fieldId,
}: {
  index: number;
  choices: DesignationChoices;
  recheck: readonly RateDate[];
  fieldId: FieldIdOf;
}) {
  const { control } = useFormContext<EngagementValues>();
  const name = `rates.${index}.designationId` as const;

  return (
    <Controller
      control={control}
      name={name}
      rules={{ deps: [...recheck] }}
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId(name)}
          label="Designation"
          required
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <DesignationPicker
              {...frame}
              ref={field.ref}
              name={field.name}
              choices={choices}
              value={field.value === "" ? null : field.value}
              onValueChange={(value) => field.onChange(value ?? "")}
              onBlur={field.onBlur}
              placeholder="Search designations"
            />
          )}
        </FormField>
      )}
    />
  );
}

function UnitBox({ index, fieldId }: { index: number; fieldId: FieldIdOf }) {
  const { control } = useFormContext<EngagementValues>();
  const name = `rates.${index}.unit` as const;

  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <FormField id={fieldId(name)} label="Per" errors={fieldErrorMessages(fieldState.error)}>
          {(frame) => (
            <Select
              value={field.value}
              onValueChange={field.onChange}
              onOpenChange={(open) => {
                if (!open) field.onBlur();
              }}
            >
              <SelectTrigger {...frame} ref={field.ref} className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {rateUnits.map((unit) => (
                  <SelectItem key={unit} value={unit}>
                    {unitNames[unit]}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          )}
        </FormField>
      )}
    />
  );
}

function dateOrNothing(text: string): string | undefined {
  return isIsoDate(text) ? text : undefined;
}
