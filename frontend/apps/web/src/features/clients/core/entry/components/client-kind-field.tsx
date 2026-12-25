"use client";

import type { ClientKind } from "@dewiride/erp-api-client";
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
import { Controller, useFormContext } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import { clientKinds } from "../../clients/lists/clients.list";
import type { ClientValues } from "../forms/client.schema";

const kindChoices: Readonly<Record<ClientKind, { readonly label: string; readonly hint: string }>> = {
  registered: {
    label: "Business in India with a GST number",
    hint: "A company, firm or person registered for GST.",
  },
  unregistered: {
    label: "Client in India without a GST number",
    hint: "A person, or a business that is not registered for GST.",
  },
  specialEconomicZone: {
    label: "SEZ unit or developer",
    hint: "In a Special Economic Zone, with a GST number of its own there.",
  },
  overseas: {
    label: "Client outside India",
    hint: "Has a country, and invoices in the currency you choose.",
  },
};

// The rules of these boxes differ from kind to kind, so what one kind's rules said of them goes once another is chosen.
const boxesOfAKind = ["gstin", "stateCode", "postalCode", "countryCode", "currency", "tan"] as const;

// The first choice carries the field's own id, so a message about the choice links to and focuses the group.
export function ClientKindField({ id }: { id: string }) {
  const { control, clearErrors } = useFormContext<ClientValues>();
  const legendId = `${id}-legend`;
  const errorId = `${id}-error`;

  return (
    <Controller
      control={control}
      name="kind"
      render={({ field, fieldState }) => {
        const errors = fieldErrorMessages(fieldState.error);
        const invalid = errors !== undefined;
        return (
          <FieldSet data-invalid={invalid || undefined} className="gap-2">
            <FieldLegend id={legendId} variant="label" className="mb-0">
              Kind of client
            </FieldLegend>
            <RadioGroup
              aria-labelledby={legendId}
              aria-describedby={invalid ? errorId : undefined}
              aria-invalid={invalid || undefined}
              value={field.value}
              onValueChange={(kind) => {
                field.onChange(kind);
                clearErrors([...boxesOfAKind]);
              }}
              className="grid gap-3 sm:grid-cols-2"
              data-testid="client-kind"
            >
              {clientKinds.map((kind, index) => {
                const itemId = index === 0 ? id : `${id}-${index}`;
                const { label, hint } = kindChoices[kind];
                return (
                  <FieldLabel key={kind} htmlFor={itemId}>
                    <Field orientation="horizontal">
                      <RadioGroupItem
                        id={itemId}
                        ref={index === 0 ? field.ref : undefined}
                        value={kind}
                        onBlur={field.onBlur}
                        aria-labelledby={`${itemId}-label`}
                        aria-describedby={`${itemId}-hint`}
                        aria-invalid={invalid || undefined}
                        className="forced-colors:data-checked:outline-2 forced-colors:data-checked:outline-offset-2"
                      />
                      <FieldContent>
                        <FieldTitle id={`${itemId}-label`}>{label}</FieldTitle>
                        <FieldDescription id={`${itemId}-hint`}>{hint}</FieldDescription>
                      </FieldContent>
                    </Field>
                  </FieldLabel>
                );
              })}
            </RadioGroup>
            {invalid ? <FieldError id={errorId} errors={errors.map((message) => ({ message }))} /> : null}
          </FieldSet>
        );
      }}
    />
  );
}
