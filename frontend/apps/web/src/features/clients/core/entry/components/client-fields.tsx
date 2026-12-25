"use client";

import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { IdentifierInput } from "@dewiride/erp-ui/components/inputs/identifier-input";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { FieldGroup } from "@dewiride/erp-ui/components/ui/field";
import { Input } from "@dewiride/erp-ui/components/ui/input";
import { Building2Icon, MailIcon, MapPinIcon, ReceiptIndianRupeeIcon, type LucideIcon } from "lucide-react";
import { useId, type ComponentProps, type ReactNode } from "react";
import { Controller, useFormContext, useWatch } from "react-hook-form";

import { CountryPicker, CurrencyPicker, IndianStatePicker } from "@/features/platform/reference-data";
import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";
import { emailMaxLength, phoneNumberMaxLength } from "@/shared/forms/schemas/contact-details";
import { identifierLengths } from "@/shared/forms/schemas/indian-identifiers";

import { maxPaymentDays, stateCodeOf, type ClientValues } from "../forms/client.schema";

import { ClientKindField } from "./client-kind-field";

type ClientBox = keyof ClientValues & string;

type TextBox = Exclude<ClientBox, "kind">;

type FieldIdOf = (name: ClientBox) => string;

interface BoxTexts {
  readonly name: TextBox;
  readonly label: string;
  readonly description?: string | undefined;
  readonly required?: boolean | undefined;
  readonly fieldId: FieldIdOf;
}

type Picker = typeof CountryPicker | typeof CurrencyPicker | typeof IndianStatePicker;

const fromGstNumber = "Filled in from the GST number";

const twoColumns = "grid min-w-0 gap-5 md:grid-cols-2";

const threeColumns = "grid min-w-0 gap-5 md:grid-cols-3";

// A new client and a changed one have the same boxes under the same names, so the fields read them from the form they sit in,
// and the kind that is chosen decides which of them are there.
export function ClientFields({ fieldId }: { fieldId: FieldIdOf }) {
  const { control } = useFormContext<ClientValues>();
  const kind = useWatch({ control, name: "kind" });
  const abroad = kind === "overseas";
  const hasGstin = kind === "registered" || kind === "specialEconomicZone";

  return (
    <>
      <Section
        title="Who the client is"
        description="Choose the kind first; the page then asks for what that kind needs."
        icon={Building2Icon}
      >
        <ClientKindField id={fieldId("kind")} />
        {hasGstin ? (
          <div className={twoColumns}>
            <IdentifierBox
              name="gstin"
              label="GST number (GSTIN)"
              description="15 characters, as on its GST registration certificate."
              required
              maxLength={identifierLengths.gstin}
              fieldId={fieldId}
            />
          </div>
        ) : null}
        <div className={twoColumns}>
          <TextField
            name="legalName"
            label="Legal name"
            description="Printed on its invoices."
            required
            fieldId={fieldId}
          />
          <TextField
            name="tradeName"
            label="Trade name"
            description="Optional. The name it does business under, when that is another one."
            fieldId={fieldId}
          />
        </div>
      </Section>

      <Section title="Address for invoices" description="Printed on its invoices." icon={MapPinIcon}>
        <div className={twoColumns}>
          <TextField name="addressLine1" label="Address line 1" required fieldId={fieldId} />
          <TextField name="addressLine2" label="Address line 2" description="Optional." fieldId={fieldId} />
        </div>
        <div className={threeColumns}>
          <TextField name="city" label="City" required fieldId={fieldId} />
          {abroad ? (
            <>
              <TextField name="postalCode" label="Postal code" description="Optional." fieldId={fieldId} />
              <PickerField
                name="countryCode"
                label="Country"
                required
                picker={CountryPicker}
                placeholder="Search countries"
                fieldId={fieldId}
              />
            </>
          ) : (
            <>
              {hasGstin ? (
                <RegisteredStateField />
              ) : (
                <PickerField
                  name="stateCode"
                  label="State"
                  required
                  picker={IndianStatePicker}
                  placeholder="Search States"
                  fieldId={fieldId}
                />
              )}
              <TextField
                name="postalCode"
                label="PIN code"
                description="6 digits."
                required
                inputMode="numeric"
                fieldId={fieldId}
              />
            </>
          )}
        </div>
      </Section>

      <Section title="Contact" description="Where the client is reached about its invoices." icon={MailIcon}>
        <div className={twoColumns}>
          <TextField
            name="invoiceEmail"
            label="Email for invoices"
            description="Optional."
            type="email"
            spellCheck={false}
            maxLength={emailMaxLength}
            fieldId={fieldId}
          />
          <TextField
            name="phoneNumber"
            label="Phone"
            description="Optional. With + and the country code, or a 10-digit Indian number with its area code."
            type="tel"
            maxLength={phoneNumberMaxLength}
            fieldId={fieldId}
          />
        </div>
      </Section>

      <Section
        title="Invoices and payment"
        description={
          abroad ? "Its invoices are in the currency you choose here." : "Its invoices are in rupees."
        }
        icon={ReceiptIndianRupeeIcon}
      >
        <div className={twoColumns}>
          {abroad ? (
            <PickerField
              name="currency"
              label="Currency"
              description="Type its code or name."
              required
              picker={CurrencyPicker}
              placeholder="Search currencies"
              fieldId={fieldId}
            />
          ) : null}
          <TextField
            name="paymentDays"
            label="Payment due (days)"
            description={`Days after the invoice date, from 0 to ${maxPaymentDays}.`}
            required
            inputMode="numeric"
            maxLength={String(maxPaymentDays).length}
            fieldId={fieldId}
          />
          {abroad ? null : (
            <IdentifierBox
              name="tan"
              label="TAN"
              description="Optional. The number it deducts tax at source (TDS) under."
              maxLength={identifierLengths.tan}
              fieldId={fieldId}
            />
          )}
        </div>
      </Section>
    </>
  );
}

function Section({
  title,
  description,
  icon: Icon,
  children,
}: {
  title: string;
  description: string;
  icon: LucideIcon;
  children: ReactNode;
}) {
  const headingId = useId();

  return (
    <Card role="group" aria-labelledby={headingId}>
      <CardHeader>
        <CardTitle>
          <h2 id={headingId} className="flex items-center gap-2">
            <Icon className="size-4 text-muted-foreground" aria-hidden />
            {title}
          </h2>
        </CardTitle>
        <CardDescription>{description}</CardDescription>
      </CardHeader>
      <CardContent>
        <FieldGroup>{children}</FieldGroup>
      </CardContent>
    </Card>
  );
}

function TextField({
  name,
  label,
  description,
  required,
  fieldId,
  ...input
}: BoxTexts & Pick<ComponentProps<"input">, "type" | "inputMode" | "maxLength" | "spellCheck">) {
  const { register, getFieldState, formState } = useFormContext<ClientValues>();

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

function IdentifierBox({
  name,
  label,
  description,
  required,
  maxLength,
  fieldId,
}: BoxTexts & { maxLength: number }) {
  const { control } = useFormContext<ClientValues>();

  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId(name)}
          label={label}
          description={description}
          required={required}
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <IdentifierInput
              {...frame}
              ref={field.ref}
              name={field.name}
              value={field.value}
              onValueChange={field.onChange}
              onBlur={field.onBlur}
              maxLength={maxLength}
            />
          )}
        </FormField>
      )}
    />
  );
}

function PickerField({
  name,
  label,
  description,
  required,
  picker: ReferencePicker,
  placeholder,
  fieldId,
}: BoxTexts & { picker: Picker; placeholder: string }) {
  const { control } = useFormContext<ClientValues>();

  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId(name)}
          label={label}
          description={description}
          required={required}
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <ReferencePicker
              {...frame}
              ref={field.ref}
              name={field.name}
              value={field.value === "" ? null : field.value}
              onValueChange={(value) => field.onChange(value ?? "")}
              onBlur={field.onBlur}
              placeholder={placeholder}
            />
          )}
        </FormField>
      )}
    />
  );
}

// A business is registered in the State its GST number starts with, so the State follows the number and nobody chooses it.
function RegisteredStateField() {
  const { control } = useFormContext<ClientValues>();
  const gstin = useWatch({ control, name: "gstin" });

  return (
    <FormField label="State" description={`${fromGstNumber}.`}>
      {(frame) => (
        <IndianStatePicker {...frame} value={stateCodeOf(gstin)} onValueChange={keepState} readOnly />
      )}
    </FormField>
  );
}

function keepState(): void {}
