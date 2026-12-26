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
  DialogTrigger,
} from "@dewiride/erp-ui/components/ui/dialog";
import { PencilIcon, PlusIcon } from "lucide-react";
import { useCallback, useState } from "react";
import { Controller } from "react-hook-form";
import { toast } from "sonner";

import { SavingDialogClose, SavingDialogCornerClose } from "@/shared/forms/client/saving-dialog-close";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { useSavingDialog, useSavingReport } from "@/shared/forms/client/use-saving-dialog";

import {
  changeGstNumberSchema,
  changeGstNumberValues,
  newGstNumberSchema,
  newGstNumberValues,
  type ChangeGstNumberValues,
  type NewGstNumberValues,
} from "../forms/gst-number.schema";
import { changeGstNumber, enterGstNumber } from "../server/actions";

import type { GstNumber } from "./gst-registration";
import { lettersOfFormerNumber, numberActionLabel, numberSaved } from "./gst-registration-text";
import { GstinField } from "./gstin-field";
import { RegistrationButton } from "./registration-button";

interface NumberFormProps {
  readonly onSaved: () => void;
  readonly onSavingChange: (saving: boolean) => void;
}

// One button enters the number and later changes it, so focus returns to it after either. The form is made anew each time the
// dialog opens, with the number as the page shows it then.
export function GstNumberDialog({
  number,
  hasLetters,
}: {
  number: GstNumber | undefined;
  hasLetters: boolean;
}) {
  const { open, saving, setOpen, setSaving, onOpenChange } = useSavingDialog();
  const [shown, setShown] = useState(number);
  const [opening, setOpening] = useState(0);
  const saved = useCallback(() => {
    setOpen(false);
    toast.success(numberSaved);
  }, [setOpen]);
  const form = { onSaved: saved, onSavingChange: setSaving };

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (next) {
          setShown(number);
          setOpening((count) => count + 1);
        }
        onOpenChange(next);
      }}
    >
      <DialogTrigger asChild>
        <RegistrationButton
          icon={number === undefined ? PlusIcon : PencilIcon}
          size="sm"
          variant={number === undefined ? "default" : "outline"}
          className="w-fit"
          data-testid="gst-number-change"
        >
          {numberActionLabel(number)}
        </RegistrationButton>
      </DialogTrigger>
      <DialogContent
        showCloseButton={false}
        className="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-lg"
      >
        <DialogHeader className="pr-8">
          <DialogTitle>{numberActionLabel(shown)}</DialogTitle>
          <DialogDescription>
            The company&apos;s own GST number. Its first two digits name the company&apos;s State.
          </DialogDescription>
        </DialogHeader>
        {shown === undefined ? (
          <EnterNumberForm key={opening} {...form} />
        ) : (
          <ChangeNumberForm key={opening} number={shown} hasLetters={hasLetters} {...form} />
        )}
        <SavingDialogCornerClose saving={saving} />
      </DialogContent>
    </Dialog>
  );
}

function EnterNumberForm({ onSaved, onSavingChange }: NumberFormProps) {
  const action = useCallback<FormAction<NewGstNumberValues>>(
    async (previous, submission) => {
      const answer = await enterGstNumber(previous, submission);
      if (answer.status === "succeeded") onSaved();
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: newGstNumberSchema,
    action,
    defaultValues: newGstNumberValues,
    idempotent: true,
  });
  useSavingReport(pending, onSavingChange);

  return (
    <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="gst-number-form">
      {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
      <Controller
        control={form.control}
        name="gstin"
        render={({ field, fieldState }) => (
          <GstinField id={fieldId("gstin")} field={field} error={fieldState.error} />
        )}
      />
      <NumberFormFooter pending={pending} ready={ready} />
    </form>
  );
}

function ChangeNumberForm({
  number,
  hasLetters,
  onSaved,
  onSavingChange,
}: NumberFormProps & { number: GstNumber; hasLetters: boolean }) {
  const action = useCallback<FormAction<ChangeGstNumberValues>>(
    async (previous, submission) => {
      const answer = await changeGstNumber(previous, submission);
      if (answer.status === "succeeded") onSaved();
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: changeGstNumberSchema,
    action,
    defaultValues: changeGstNumberValues(number),
  });
  useSavingReport(pending, onSavingChange);
  const noticeId = hasLetters ? `${fieldId("gstin")}-letters` : undefined;

  return (
    <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="gst-number-form">
      {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
      {noticeId === undefined ? null : (
        <p id={noticeId} className="rounded-md bg-info/10 px-3 py-2 text-sm text-info dark:bg-info/20">
          {lettersOfFormerNumber}
        </p>
      )}
      <Controller
        control={form.control}
        name="gstin"
        render={({ field, fieldState }) => (
          <GstinField id={fieldId("gstin")} field={field} error={fieldState.error} noticeId={noticeId} />
        )}
      />
      <NumberFormFooter pending={pending} ready={ready} />
    </form>
  );
}

function NumberFormFooter({ pending, ready }: { pending: boolean; ready: boolean }) {
  return (
    <DialogFooter>
      <SavingDialogClose saving={pending} variant="outline">
        Cancel
      </SavingDialogClose>
      <SubmitButton pending={pending} ready={ready} data-testid="gst-number-save">
        Save
      </SubmitButton>
    </DialogFooter>
  );
}
