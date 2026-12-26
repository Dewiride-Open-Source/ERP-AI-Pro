"use client";

import {
  Field,
  FieldContent,
  FieldDescription,
  FieldError,
  FieldLabel,
  FieldLegend,
  FieldSet,
  FieldTitle,
} from "@dewiride/erp-ui/components/ui/field";
import { RadioGroup, RadioGroupItem } from "@dewiride/erp-ui/components/ui/radio-group";
import { keepFocus } from "@dewiride/erp-ui/lib/pointer/keep-focus";
import type { RefCallBack } from "react-hook-form";

export interface ChoiceCard<TValue extends string> {
  readonly value: TValue;
  readonly label: string;
  readonly hint: string;
}

// One choice of a form as cards that say what each of them means. No card is ticked while the value is empty, and a choice that can
// start so is marked as required. The first card carries the field's own id, so a message about the choice links to and focuses the
// group.
export function ChoiceCards<TValue extends string>({
  id,
  legend,
  required = false,
  choices,
  value,
  errors,
  onChoose,
  onBlur,
  fieldRef,
  testId,
}: {
  id: string;
  legend: string;
  required?: boolean;
  choices: readonly ChoiceCard<TValue>[];
  value: TValue | "";
  errors: readonly string[] | undefined;
  onChoose: (value: string) => void;
  onBlur: () => void;
  fieldRef: RefCallBack;
  testId: string;
}) {
  const legendId = `${id}-legend`;
  const errorId = `${id}-error`;
  const invalid = errors !== undefined;

  return (
    <FieldSet data-invalid={invalid || undefined} className="gap-2">
      <FieldLegend id={legendId} variant="label" className="mb-2">
        {legend}
        {required ? (
          <span aria-hidden="true" className="font-normal text-muted-foreground">
            {" "}
            (required)
          </span>
        ) : null}
      </FieldLegend>
      <RadioGroup
        aria-labelledby={legendId}
        aria-describedby={invalid ? errorId : undefined}
        aria-invalid={invalid || undefined}
        aria-required={required || undefined}
        value={value}
        onValueChange={onChoose}
        onMouseDown={keepFocus}
        className="grid gap-3 sm:grid-cols-2"
        data-testid={testId}
      >
        {choices.map((choice, index) => {
          const itemId = index === 0 ? id : `${id}-${index}`;
          return (
            <FieldLabel key={choice.value} htmlFor={itemId}>
              <Field orientation="horizontal">
                <RadioGroupItem
                  id={itemId}
                  ref={index === 0 ? fieldRef : undefined}
                  value={choice.value}
                  onBlur={onBlur}
                  aria-labelledby={`${itemId}-label`}
                  aria-describedby={`${itemId}-hint`}
                  aria-invalid={invalid || undefined}
                  className="forced-colors:data-checked:outline-2 forced-colors:data-checked:outline-offset-2"
                />
                <FieldContent>
                  <FieldTitle id={`${itemId}-label`}>{choice.label}</FieldTitle>
                  <FieldDescription id={`${itemId}-hint`}>{choice.hint}</FieldDescription>
                </FieldContent>
              </Field>
            </FieldLabel>
          );
        })}
      </RadioGroup>
      {invalid ? <FieldError id={errorId} errors={errors.map((message) => ({ message }))} /> : null}
    </FieldSet>
  );
}
