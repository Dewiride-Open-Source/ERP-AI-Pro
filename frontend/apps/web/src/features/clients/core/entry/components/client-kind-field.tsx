"use client";

import type { ClientKind } from "@dewiride/erp-api-client";
import { Controller, useFormContext } from "react-hook-form";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import { clientKinds } from "../../clients/lists/clients.list";
import type { ClientValues } from "../forms/client.schema";

import { ChoiceCards, type ChoiceCard } from "./choice-cards";

const kindTexts: Readonly<Record<ClientKind, { readonly label: string; readonly hint: string }>> = {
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

const kindChoices: readonly ChoiceCard<ClientKind>[] = clientKinds.map((kind) => ({
  value: kind,
  ...kindTexts[kind],
}));

// The rules of these boxes differ from kind to kind, so what one kind's rules said of them goes once another is chosen.
const boxesOfAKind = ["gstin", "stateCode", "postalCode", "countryCode", "currency", "tan"] as const;

export function ClientKindField({ id }: { id: string }) {
  const { control, clearErrors } = useFormContext<ClientValues>();

  return (
    <Controller
      control={control}
      name="kind"
      render={({ field, fieldState }) => (
        <ChoiceCards
          id={id}
          legend="Kind of client"
          choices={kindChoices}
          value={field.value}
          errors={fieldErrorMessages(fieldState.error)}
          onChoose={(kind) => {
            field.onChange(kind);
            clearErrors([...boxesOfAKind]);
          }}
          onBlur={field.onBlur}
          fieldRef={field.ref}
          testId="client-kind"
        />
      )}
    />
  );
}
