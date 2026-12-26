"use client";

import type { ClientTaxDeduction } from "@dewiride/erp-api-client";
import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@dewiride/erp-ui/components/ui/dialog";
import { PencilIcon } from "lucide-react";
import { useCallback, useState } from "react";
import { Controller } from "react-hook-form";
import { toast } from "sonner";

import { fieldErrorMessages } from "@/shared/forms/client/form-feedback";
import { SavingDialogClose, SavingDialogCornerClose } from "@/shared/forms/client/saving-dialog-close";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { useSavingDialog, useSavingReport } from "@/shared/forms/client/use-saving-dialog";

import { ClientActionButton } from "../../details/components/client-action-controls";
import { ChoiceCards } from "../../entry/components/choice-cards";
import {
  taxDeductions,
  taxDeductionSchema,
  taxDeductionValues,
  type TaxDeductionValues,
} from "../forms/tax-deduction.schema";
import { chooseTaxDeduction } from "../server/actions";

import { deductionHint, deductionLabel, deductionSaved, deductionTitle } from "./tax-text";
import type { DeductionRates } from "./taxes";

interface ChoiceProps {
  readonly clientId: string;
  readonly version: string;
  readonly chosen: ClientTaxDeduction | undefined;
  readonly rates: DeductionRates;
}

// One button chooses and later changes, so focus returns to it after either. The form is made anew each time the dialog opens,
// from the client as the page shows it then.
export function TaxDeductionDialog({ clientId, version, chosen, rates }: ChoiceProps) {
  const { open, saving, setOpen, setSaving, onOpenChange } = useSavingDialog();
  const [shown, setShown] = useState({ version, chosen });
  const [opening, setOpening] = useState(0);
  const saved = useCallback(() => {
    setOpen(false);
    toast.success(deductionSaved);
  }, [setOpen]);

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (next) {
          setShown({ version, chosen });
          setOpening((count) => count + 1);
        }
        onOpenChange(next);
      }}
    >
      <DialogTrigger asChild>
        <ClientActionButton
          pending={false}
          icon={PencilIcon}
          variant="outline"
          size="sm"
          aria-label={
            chosen === undefined
              ? "Choose the tax this client holds back"
              : "Change the tax this client holds back"
          }
          className="w-fit"
          data-testid="client-deduction-change"
        >
          {chosen === undefined ? "Choose" : "Change"}
        </ClientActionButton>
      </DialogTrigger>
      <DialogContent
        showCloseButton={false}
        className="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-2xl"
      >
        <TaxDeductionForm
          key={opening}
          clientId={clientId}
          rates={rates}
          onSaved={saved}
          onSavingChange={setSaving}
          {...shown}
        />
        <SavingDialogCornerClose saving={saving} />
      </DialogContent>
    </Dialog>
  );
}

function TaxDeductionForm({
  clientId,
  version,
  chosen,
  rates,
  onSaved,
  onSavingChange,
}: ChoiceProps & {
  readonly onSaved: () => void;
  readonly onSavingChange: (saving: boolean) => void;
}) {
  const action = useCallback<FormAction<TaxDeductionValues>>(
    async (previous, submission) => {
      const answer = await chooseTaxDeduction(previous, submission);
      if (answer.status === "succeeded") onSaved();
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: taxDeductionSchema,
    action,
    defaultValues: taxDeductionValues(clientId, chosen, version),
  });
  useSavingReport(pending, onSavingChange);

  return (
    <>
      <DialogHeader className="pr-8">
        <DialogTitle>{deductionTitle}</DialogTitle>
        <DialogDescription>
          The client pays this part of each payment to the government in the company&apos;s name. The kind of
          work decides how much it is.
        </DialogDescription>
      </DialogHeader>
      <form
        noValidate
        method="post"
        onSubmit={onSubmit}
        className="grid gap-4"
        data-testid="client-deduction-form"
      >
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <Controller
          control={form.control}
          name="taxDeduction"
          render={({ field, fieldState }) => (
            <ChoiceCards
              id={fieldId("taxDeduction")}
              legend="This client holds back tax for"
              required
              choices={taxDeductions.map((deduction) => ({
                value: deduction,
                label: deductionLabel(deduction),
                hint: deductionHint(deduction, rates[deduction]),
              }))}
              value={field.value ?? ""}
              errors={fieldErrorMessages(fieldState.error)}
              onChoose={field.onChange}
              onBlur={field.onBlur}
              fieldRef={field.ref}
              testId="client-deduction-choices"
            />
          )}
        />
        <DialogFooter>
          <SavingDialogClose saving={pending} variant="outline">
            Cancel
          </SavingDialogClose>
          <SubmitButton pending={pending} ready={ready} data-testid="client-deduction-save">
            Save
          </SubmitButton>
        </DialogFooter>
      </form>
    </>
  );
}
