"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { FieldGroup } from "@dewiride/erp-ui/components/ui/field";
import { Input } from "@dewiride/erp-ui/components/ui/input";
import type { ComponentProps } from "react";
import { Controller, useFormContext } from "react-hook-form";

import { CheckboxGroup } from "@/shared/forms/client/checkbox-group";
import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";
import { emailMaxLength, phoneNumberMaxLength } from "@/shared/forms/schemas/contact-details";

import type { ContactValues } from "../forms/contact.schema";

import { contactForLabel, purposeChoices } from "./contact-text";

type TextBox = "name" | "jobTitle" | "workEmail" | "phoneNumber";

type FieldIdOf = (name: TextBox | "contactFor") => string;

export function ContactFields({ fieldId }: { fieldId: FieldIdOf }) {
  const { control, getValues, clearErrors } = useFormContext<ContactValues>();

  // The message that a phone number or an email is missing stands beside the phone number, and an email answers it too.
  const answerMissingPhoneNumber = () => {
    if (getValues("phoneNumber").trim() === "") clearErrors("phoneNumber");
  };

  return (
    <FieldGroup>
      <TextField name="name" label="Name" required fieldId={fieldId} />
      <TextField name="jobTitle" label="Job title" description="Optional." fieldId={fieldId} />
      <Controller
        control={control}
        name="contactFor"
        render={({ field, fieldState }) => (
          <CheckboxGroup
            id={fieldId("contactFor")}
            ref={field.ref}
            legend={contactForLabel}
            description="Tick any of them. With none ticked, it is a general contact."
            choices={purposeChoices}
            value={field.value}
            onValueChange={field.onChange}
            onBlur={field.onBlur}
            errors={fieldErrorMessages(fieldState.error)}
          />
        )}
      />
      <TextField
        name="workEmail"
        label="Work email"
        description="Optional when you enter a phone number."
        type="email"
        spellCheck={false}
        maxLength={emailMaxLength}
        onValueChange={answerMissingPhoneNumber}
        fieldId={fieldId}
      />
      <TextField
        name="phoneNumber"
        label="Phone number"
        description="Optional when you enter a work email. With + and the country code, or a 10-digit Indian number with its area code."
        type="tel"
        maxLength={phoneNumberMaxLength}
        fieldId={fieldId}
      />
    </FieldGroup>
  );
}

function TextField({
  name,
  label,
  description,
  required,
  onValueChange,
  fieldId,
  ...input
}: {
  name: TextBox;
  label: string;
  description?: string | undefined;
  required?: boolean | undefined;
  onValueChange?: (() => void) | undefined;
  fieldId: FieldIdOf;
} & Pick<ComponentProps<"input">, "type" | "maxLength" | "spellCheck">) {
  const { register, getFieldState, formState } = useFormContext<ContactValues>();

  return (
    <FormField
      id={fieldId(name)}
      label={label}
      description={description}
      required={required}
      errors={fieldErrorMessages(getFieldState(name, formState).error)}
    >
      {(frame) => (
        <Input
          {...frame}
          {...register(name, { onChange: () => onValueChange?.() })}
          {...input}
          autoComplete="off"
        />
      )}
    </FormField>
  );
}
