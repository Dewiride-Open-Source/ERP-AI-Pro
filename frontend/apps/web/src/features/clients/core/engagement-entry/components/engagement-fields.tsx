"use client";

import type { ComboboxOption } from "@dewiride/erp-ui/components/combobox/combobox";
import { FormField } from "@dewiride/erp-ui/components/forms/form-field";
import { isIsoDate } from "@dewiride/erp-ui/lib/calendar-date";
import { BriefcaseBusinessIcon, FileCheckIcon, HandCoinsIcon, UserRoundCheckIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Controller, useFormContext, useWatch } from "react-hook-form";

import { ColleaguePicker, type DesignationChoices } from "@/features/identity/users";
import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";

import { amountsInText } from "../../engagements/components/engagement-text";
import { FormSection } from "../../entry/components/form-section";
import {
  maxReminderDays,
  orderNumberMaxLength,
  type AmountStyle,
  type EngagementValues,
} from "../forms/engagement.schema";

import { BillingField } from "./billing-field";
import { AmountBox, DateBox, TextBox, type FieldIdOf } from "./engagement-boxes";
import { MilestoneRows } from "./milestone-rows";
import { rateDates, RateRows } from "./rate-rows";

// What the page read for the form: how amounts of the contract's currency are written, the designations a rate may be for and
// the person who is responsible when the form opens.
export interface EngagementChoices {
  readonly currency: string;
  readonly style: AmountStyle;
  readonly designations: DesignationChoices;
  readonly responsible: ComboboxOption | undefined;
}

const twoColumns = "grid min-w-0 gap-5 md:grid-cols-2";

// A contract that is added and one that is changed have the same boxes under the same names, so the fields read them from the form
// they sit in; only the files differ, because a file belongs to a contract that is already stored.
export function EngagementFields({
  choices,
  files,
  fieldId,
}: {
  choices: EngagementChoices;
  files: ReactNode;
  fieldId: FieldIdOf;
}) {
  const { currency, style, designations, responsible } = choices;
  const { control } = useFormContext<EngagementValues>();
  const [startsOn, billing] = useWatch({ control, name: ["startsOn", "billing"] });
  const rateCount = useWatch({ control, name: "rates", compute: (rates) => rates.length });
  const dates = rateDates(rateCount);

  return (
    <>
      <FormSection
        title="The contract"
        description="Its name and the days it runs."
        icon={BriefcaseBusinessIcon}
      >
        <TextBox name="name" label="Name" description="Such as Website rebuild." required fieldId={fieldId} />
        <div className={twoColumns}>
          <DateBox
            name="startsOn"
            label="Starts on"
            required
            recheck={["endsOn", ...dates]}
            fieldId={fieldId}
          />
          <DateBox
            name="endsOn"
            label="Ends on"
            description="Optional. Empty means it goes on."
            min={isIsoDate(startsOn) ? startsOn : undefined}
            recheck={dates}
            fieldId={fieldId}
          />
        </div>
      </FormSection>

      <FormSection title="How it is billed" description={amountsInText(currency)} icon={HandCoinsIcon}>
        <BillingField id={fieldId("billing")} />
        {billing === "timeWorked" ? (
          <RateRows designations={designations} style={style} fieldId={fieldId} />
        ) : null}
        {billing === "fixedPrice" ? (
          <div className={twoColumns}>
            <AmountBox name="amount" label="Price" style={style} fieldId={fieldId} />
          </div>
        ) : null}
        {billing === "monthly" ? (
          <div className={twoColumns}>
            <AmountBox name="amount" label="Amount a month" style={style} fieldId={fieldId} />
          </div>
        ) : null}
        {billing === "milestones" ? <MilestoneRows style={style} fieldId={fieldId} /> : null}
      </FormSection>

      <FormSection
        title="Order and agreement"
        description="What the client ordered it with and signed for it."
        icon={FileCheckIcon}
      >
        <div className={twoColumns}>
          <TextBox
            name="orderNumber"
            label="Client's order number"
            description={`Optional. Up to ${orderNumberMaxLength} characters, as an e-invoice takes it.`}
            spellCheck={false}
            fieldId={fieldId}
          />
          <DateBox
            name="orderDate"
            label="Date of the order"
            description="Optional."
            recheck={["orderNumber"]}
            fieldId={fieldId}
          />
        </div>
        {files}
      </FormSection>

      <FormSection
        title="Who looks after it"
        description="The person who answers for the contract and hears of its end."
        icon={UserRoundCheckIcon}
      >
        <div className={twoColumns}>
          <ResponsibleBox chosen={responsible} fieldId={fieldId} />
          <TextBox
            name="reminderDays"
            label="Remind before the end (days)"
            description={`The email to the person responsible, 0 to ${maxReminderDays} days before the last day. Empty means no email.`}
            inputMode="numeric"
            maxLength={String(maxReminderDays).length}
            fieldId={fieldId}
          />
        </div>
      </FormSection>
    </>
  );
}

function ResponsibleBox({ chosen, fieldId }: { chosen: ComboboxOption | undefined; fieldId: FieldIdOf }) {
  const { control } = useFormContext<EngagementValues>();

  return (
    <Controller
      control={control}
      name="responsibleId"
      render={({ field, fieldState }) => (
        <FormField
          id={fieldId("responsibleId")}
          label="Person responsible"
          description="Type part of a name; only active people are listed."
          required
          errors={fieldErrorMessages(fieldState.error)}
        >
          {(frame) => (
            <ColleaguePicker
              {...frame}
              ref={field.ref}
              name={field.name}
              chosen={chosen}
              value={field.value === "" ? null : field.value}
              onValueChange={(value) => field.onChange(value ?? "")}
              onBlur={field.onBlur}
              placeholder="Search active people"
            />
          )}
        </FormField>
      )}
    />
  );
}
