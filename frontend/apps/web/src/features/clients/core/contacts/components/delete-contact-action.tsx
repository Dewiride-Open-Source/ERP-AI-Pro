"use client";

import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Trash2Icon } from "lucide-react";
import { useTransition } from "react";
import { toast } from "sonner";

import { useFocusAfterDeletion } from "@/shared/feedback/use-focus-after-deletion";

import { ClientActionButton, settleClientAction } from "../../details/components/client-action-controls";
import { goneFromList, type ClientActionRefusal } from "../../details/components/client-action-text";
import { deleteContact } from "../server/actions";

import { contactAlreadyDeleted, contactDeletion, deleteLabel } from "./contact-text";

// Focus returns to Delete when the confirmation closes, so a refusal shows beside the button that has it; a deleted contact
// leaves the list with its button, so focus moves to the list's heading.
export function DeleteContactAction({
  clientId,
  contactId,
  name,
  focusAfterDeleteId,
  onRefusal,
}: {
  clientId: string;
  contactId: string;
  name: string;
  focusAfterDeleteId: string;
  onRefusal: (refusal: ClientActionRefusal | undefined) => void;
}) {
  const [pending, startDeletion] = useTransition();
  const focusAfterDeletion = useFocusAfterDeletion(focusAfterDeleteId);
  const question = contactDeletion(name);

  const remove = () => {
    onRefusal(undefined);
    startDeletion(async () => {
      const outcome = await settleClientAction(() => deleteContact(clientId, contactId));
      if (!outcome.done) {
        onRefusal(outcome);
        return;
      }
      focusAfterDeletion();
      if (outcome.alreadyDeleted) toast.info(goneFromList(name), { description: contactAlreadyDeleted });
      else toast.success(question.done);
    });
  };

  return (
    <ConfirmDialog
      trigger={
        <ClientActionButton
          pending={pending}
          icon={Trash2Icon}
          variant="ghost"
          size="sm"
          aria-label={deleteLabel(name)}
          data-testid="contact-delete"
        >
          <span className="max-sm:sr-only">Delete</span>
        </ClientActionButton>
      }
      title={question.title}
      description={question.description}
      cancelLabel={question.cancel}
      confirmLabel={question.confirm}
      tone="destructive"
      onConfirm={remove}
    />
  );
}
