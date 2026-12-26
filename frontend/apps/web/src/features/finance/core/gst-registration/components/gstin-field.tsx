"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { IdentifierInput } from "@dewiride/erp-ui/components/inputs/identifier-input";
import type { FieldError, RefCallBack } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";
import { identifierLengths } from "@/shared/forms/schemas/indian-identifiers";

export function GstinField({
  id,
  field,
  error,
  noticeId,
}: {
  id: string;
  field: {
    readonly name: string;
    readonly value: string;
    readonly onChange: (value: string) => void;
    readonly onBlur: () => void;
    readonly ref: RefCallBack;
  };
  error: FieldError | undefined;
  noticeId?: string | undefined;
}) {
  return (
    <FormField
      id={id}
      label="GST number (GSTIN)"
      description="15 letters and digits."
      required
      errors={fieldErrorMessages(error)}
    >
      {(frame) => (
        <IdentifierInput
          {...frame}
          aria-describedby={
            noticeId === undefined ? frame["aria-describedby"] : `${frame["aria-describedby"]} ${noticeId}`
          }
          ref={field.ref}
          name={field.name}
          value={field.value}
          onValueChange={field.onChange}
          onBlur={field.onBlur}
          maxLength={identifierLengths.gstin}
        />
      )}
    </FormField>
  );
}
