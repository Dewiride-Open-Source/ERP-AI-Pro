"use client";

import { Checkbox } from "@dewiride/erp-ui/components/ui/checkbox";
import { FieldDescription, FieldError, FieldLegend, FieldSet } from "@dewiride/erp-ui/components/ui/field";
import { Label } from "@dewiride/erp-ui/components/ui/label";
import type { Ref } from "react";

import { withChoice, type Choice } from "./ticked-choices";

// The first box carries the field's own id, so a message about the group links to and focuses its first choice.
export function CheckboxGroup<TValue extends string>({
  id,
  legend,
  description,
  choices,
  value,
  onValueChange,
  onBlur,
  errors,
  ref,
}: {
  id: string;
  legend: string;
  description?: string | undefined;
  choices: readonly Choice<TValue>[];
  value: readonly TValue[];
  onValueChange: (value: TValue[]) => void;
  onBlur: () => void;
  errors?: readonly string[] | undefined;
  ref?: Ref<HTMLButtonElement> | undefined;
}) {
  const descriptionId = `${id}-description`;
  const errorId = `${id}-error`;
  const messages = errors?.filter((message) => message !== "") ?? [];
  const invalid = messages.length > 0;
  const describedBy = [description === undefined ? "" : descriptionId, invalid ? errorId : ""]
    .filter((part) => part !== "")
    .join(" ");

  return (
    <FieldSet
      data-invalid={invalid || undefined}
      aria-describedby={describedBy === "" ? undefined : describedBy}
      className="gap-3"
    >
      <FieldLegend variant="label" className="mb-0">
        {legend}
      </FieldLegend>
      {description === undefined ? null : (
        <FieldDescription id={descriptionId}>{description}</FieldDescription>
      )}
      {choices.map((choice, index) => {
        const boxId = index === 0 ? id : `${id}-${choice.value}`;
        return (
          <div key={choice.value} className="flex items-center gap-2">
            <Checkbox
              id={boxId}
              ref={index === 0 ? ref : undefined}
              checked={value.includes(choice.value)}
              onCheckedChange={(checked) =>
                onValueChange(withChoice(choices, value, choice.value, checked === true))
              }
              onBlur={onBlur}
              aria-invalid={invalid || undefined}
            />
            <Label htmlFor={boxId}>{choice.label}</Label>
          </div>
        );
      })}
      {invalid ? <FieldError id={errorId} errors={messages.map((message) => ({ message }))} /> : null}
    </FieldSet>
  );
}
