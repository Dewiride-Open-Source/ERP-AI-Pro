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
import { FormProvider } from "react-hook-form";

import { SavingDialogClose, SavingDialogCornerClose } from "@/shared/forms/client/saving-dialog-close";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { useSavingReport } from "@/shared/forms/client/use-saving-dialog";

import {
  changeContactSchema,
  changeContactValues,
  newContactSchema,
  newContactValues,
  type ChangeableContact,
  type ChangeContactValues,
  type ContactValues,
} from "../forms/contact.schema";
import { addContact, changeContact } from "../server/actions";

import { ContactFields } from "./contact-fields";
import { addedMessage, changeLabel, changedMessage } from "./contact-text";

export type ContactDialogTarget =
  | { readonly kind: "add"; readonly returnFocusTo: string }
  | { readonly kind: "change"; readonly contact: ChangeableContact; readonly returnFocusTo: string };

interface ContactFormProps {
  readonly clientId: string;
  readonly onSaved: (message: string) => void;
  readonly onSavingChange: (saving: boolean) => void;
}

// One dialog serves every contact, so a renamed contact that moves to another place in the alphabetical list gets focus back
// on its own Change button, found by id, rather than on a button the move replaced.
export function ContactDialog({
  clientId,
  target,
  opening,
  open,
  saving,
  onOpenChange,
  onSaved,
  onSavingChange,
  fallbackFocusId,
}: ContactFormProps & {
  target: ContactDialogTarget | undefined;
  opening: number;
  open: boolean;
  saving: boolean;
  onOpenChange: (open: boolean) => void;
  fallbackFocusId: string;
}) {
  const form = { clientId, onSaved, onSavingChange };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        showCloseButton={false}
        className="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-lg"
        onCloseAutoFocus={(event) => {
          event.preventDefault();
          const returnTo = target === undefined ? null : document.getElementById(target.returnFocusTo);
          (returnTo ?? document.getElementById(fallbackFocusId))?.focus();
        }}
      >
        {target?.kind === "change" ? (
          <ChangeContactForm key={opening} contact={target.contact} {...form} />
        ) : (
          <AddContactForm key={opening} {...form} />
        )}
        <SavingDialogCornerClose saving={saving} />
      </DialogContent>
    </Dialog>
  );
}

function AddContactForm({ clientId, onSaved, onSavingChange }: ContactFormProps) {
  const action = useCallback<FormAction<ContactValues>>(
    async (previous, submission) => {
      const answer = await addContact(previous, submission);
      if (answer.status === "succeeded") onSaved(addedMessage(submission.values.name.trim()));
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: newContactSchema,
    action,
    defaultValues: newContactValues(clientId),
    idempotent: true,
  });
  useSavingReport(pending, onSavingChange);

  return (
    <FormProvider {...form}>
      <DialogHeader className="pr-8">
        <DialogTitle>Add a contact</DialogTitle>
        <DialogDescription>A person at this client the company writes to or calls.</DialogDescription>
      </DialogHeader>
      <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="contact-form">
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <ContactFields fieldId={fieldId} />
        <DialogFooter>
          <SavingDialogClose saving={pending} variant="outline">
            Cancel
          </SavingDialogClose>
          <SubmitButton pending={pending} ready={ready} data-testid="contact-save">
            Add the contact
          </SubmitButton>
        </DialogFooter>
      </form>
    </FormProvider>
  );
}

function ChangeContactForm({
  clientId,
  contact,
  onSaved,
  onSavingChange,
}: ContactFormProps & { contact: ChangeableContact }) {
  const action = useCallback<FormAction<ChangeContactValues>>(
    async (previous, submission) => {
      const answer = await changeContact(previous, submission);
      if (answer.status === "succeeded") onSaved(changedMessage(submission.values.name.trim()));
      return answer;
    },
    [onSaved],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: changeContactSchema,
    action,
    defaultValues: changeContactValues(clientId, contact),
  });
  useSavingReport(pending, onSavingChange);

  return (
    <FormProvider {...form}>
      <DialogHeader className="pr-8">
        <DialogTitle className="wrap-anywhere">{changeLabel(contact.name)}</DialogTitle>
        <DialogDescription>The details of this contact as they are from now on.</DialogDescription>
      </DialogHeader>
      <form noValidate method="post" onSubmit={onSubmit} className="grid gap-4" data-testid="contact-form">
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <ContactFields fieldId={fieldId} />
        <DialogFooter>
          <SavingDialogClose saving={pending} variant="outline">
            Cancel
          </SavingDialogClose>
          <SubmitButton pending={pending} ready={ready} data-testid="contact-save">
            Save
          </SubmitButton>
        </DialogFooter>
      </form>
    </FormProvider>
  );
}
