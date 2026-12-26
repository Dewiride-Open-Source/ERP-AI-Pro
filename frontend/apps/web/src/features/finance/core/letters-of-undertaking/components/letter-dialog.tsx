"use client";

import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@dewiride/erp-ui/components/ui/dialog";
import { useCallback } from "react";
import { Controller } from "react-hook-form";

import { SavingDialogClose, SavingDialogCornerClose } from "@/shared/forms/client/saving-dialog-close";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { useSavingReport } from "@/shared/forms/client/use-saving-dialog";

import type { LetterOfUndertaking } from "../../gst-registration/components/gst-registration";
import {
  changeLetterSchema,
  changeLetterValues,
  newLetterSchema,
  newLetterValues,
  type ChangeLetterValues,
  type NewLetterValues,
} from "../forms/letter.schema";
import { addLetter, changeLetter } from "../server/actions";

import { FinancialYearField, LetterNumberField } from "./letter-fields";
import { changeLetterLabel, letterAdded, letterChanged } from "./letter-text";

export type LetterDialogTarget =
  | {
      readonly kind: "add";
      readonly years: readonly string[];
      readonly currentYear: string;
      readonly returnFocusTo: string;
    }
  | { readonly kind: "change"; readonly letter: LetterOfUndertaking; readonly returnFocusTo: string };

interface LetterFormProps {
  readonly onSaved: (message: string) => void;
  readonly onSavingChange: (saving: boolean) => void;
}

// One dialog serves every LUT, and focus goes back to where its target says, found by its id.
export function LetterDialog({
  target,
  opening,
  open,
  saving,
  onOpenChange,
  ...form
}: LetterFormProps & {
  target: LetterDialogTarget | undefined;
  opening: number;
  open: boolean;
  saving: boolean;
  onOpenChange: (open: boolean) => void;
}) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        showCloseButton={false}
        className="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-lg"
        onCloseAutoFocus={(event) => {
          event.preventDefault();
          if (target !== undefined) document.getElementById(target.returnFocusTo)?.focus();
        }}
      >
        {target?.kind === "add" ? (
          <AddLetterForm key={opening} years={target.years} currentYear={target.currentYear} {...form} />
        ) : null}
        {target?.kind === "change" ? (
          <ChangeLetterForm key={opening} letter={target.letter} {...form} />
        ) : null}
        <SavingDialogCornerClose saving={saving} />
      </DialogContent>
    </Dialog>
  );
}

function AddLetterForm({
  years,
  currentYear,
  onSaved,
  onSavingChange,
}: LetterFormProps & { years: readonly string[]; currentYear: string }) {
  const action = useCallback<FormAction<NewLetterValues>>(
    async (previous, submission) => {
      const answer = await addLetter(previous, submission);
      if (answer.status === "succeeded") onSaved(letterAdded(submission.values.financialYear));
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: newLetterSchema,
    action,
    defaultValues: newLetterValues(years, currentYear),
    idempotent: true,
  });
  useSavingReport(pending, onSavingChange);

  return (
    <>
      <DialogHeader className="pr-8">
        <DialogTitle>Add an LUT</DialogTitle>
        <DialogDescription>
          The letter of undertaking the company gave on the GST portal for a financial year.
        </DialogDescription>
      </DialogHeader>
      <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="letter-form">
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <Controller
          control={form.control}
          name="financialYear"
          render={({ field, fieldState }) => (
            <FinancialYearField
              id={fieldId("financialYear")}
              years={years}
              field={field}
              error={fieldState.error}
            />
          )}
        />
        <LetterNumberField
          id={fieldId("number")}
          registration={form.register("number")}
          error={form.formState.errors.number}
        />
        <DialogFooter>
          <SavingDialogClose saving={pending} variant="outline">
            Cancel
          </SavingDialogClose>
          <SubmitButton pending={pending} ready={ready} data-testid="letter-save">
            Add the LUT
          </SubmitButton>
        </DialogFooter>
      </form>
    </>
  );
}

function ChangeLetterForm({
  letter,
  onSaved,
  onSavingChange,
}: LetterFormProps & { letter: LetterOfUndertaking }) {
  const { financialYear } = letter;
  const action = useCallback<FormAction<ChangeLetterValues>>(
    async (previous, submission) => {
      const answer = await changeLetter(previous, submission);
      if (answer.status === "succeeded") onSaved(letterChanged(financialYear));
      return answer;
    },
    [financialYear, onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: changeLetterSchema,
    action,
    defaultValues: changeLetterValues(letter),
  });
  useSavingReport(pending, onSavingChange);

  return (
    <>
      <DialogHeader className="pr-8">
        <DialogTitle>{changeLetterLabel(financialYear)}</DialogTitle>
        <DialogDescription>The number as the GST portal shows it.</DialogDescription>
      </DialogHeader>
      <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="letter-form">
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <LetterNumberField
          id={fieldId("number")}
          registration={form.register("number")}
          error={form.formState.errors.number}
        />
        <DialogFooter>
          <SavingDialogClose saving={pending} variant="outline">
            Cancel
          </SavingDialogClose>
          <SubmitButton pending={pending} ready={ready} data-testid="letter-save">
            Save
          </SubmitButton>
        </DialogFooter>
      </form>
    </>
  );
}
