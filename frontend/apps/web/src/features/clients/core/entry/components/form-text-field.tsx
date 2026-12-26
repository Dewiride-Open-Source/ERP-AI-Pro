"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { Input } from "@dewiride/erp-ui/components/ui/input";
import type { ComponentProps } from "react";
import { useFormContext, type FieldPath, type FieldValues } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

export function FormTextField<TValues extends FieldValues>({
  name,
  label,
  description,
  required,
  fieldId,
  ...input
}: {
  name: FieldPath<TValues>;
  label: string;
  description?: string | undefined;
  required?: boolean | undefined;
  fieldId: (name: FieldPath<TValues>) => string;
} & Pick<ComponentProps<"input">, "type" | "inputMode" | "maxLength" | "spellCheck">) {
  const { register, getFieldState, formState } = useFormContext<TValues>();

  return (
    <FormField
      id={fieldId(name)}
      label={label}
      description={description}
      required={required}
      errors={fieldErrorMessages(getFieldState(name, formState).error)}
    >
      {(frame) => <Input {...frame} {...register(name)} {...input} autoComplete="off" />}
    </FormField>
  );
}
