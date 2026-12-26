"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { Input } from "@dewiride/erp-ui/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@dewiride/erp-ui/components/ui/select";
import type { FieldError, RefCallBack, UseFormRegisterReturn } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

export function FinancialYearField({
  id,
  years,
  field,
  error,
}: {
  id: string;
  years: readonly string[];
  field: {
    readonly value: string;
    readonly onChange: (value: string) => void;
    readonly onBlur: () => void;
    readonly ref: RefCallBack;
  };
  error: FieldError | undefined;
}) {
  return (
    <FormField
      id={id}
      label="Financial year"
      description="An LUT is valid for one financial year, from 1 April to 31 March."
      required
      errors={fieldErrorMessages(error)}
    >
      {(frame) => (
        <Select
          value={field.value}
          onValueChange={field.onChange}
          onOpenChange={(open) => {
            if (!open) field.onBlur();
          }}
        >
          <SelectTrigger {...frame} ref={field.ref} className="w-full">
            <SelectValue placeholder="Choose the year" />
          </SelectTrigger>
          <SelectContent>
            {years.map((year) => (
              <SelectItem key={year} value={year}>
                {year}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      )}
    </FormField>
  );
}

export function LetterNumberField({
  id,
  registration,
  error,
}: {
  id: string;
  registration: UseFormRegisterReturn<"number">;
  error: FieldError | undefined;
}) {
  return (
    <FormField
      id={id}
      label="LUT number"
      description="The reference number (ARN) the GST portal gave the LUT."
      required
      errors={fieldErrorMessages(error)}
    >
      {(frame) => (
        <Input
          {...frame}
          {...registration}
          autoComplete="off"
          autoCapitalize="characters"
          spellCheck={false}
        />
      )}
    </FormField>
  );
}
