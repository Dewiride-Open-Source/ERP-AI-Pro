"use client";

import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Trash2Icon } from "lucide-react";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import { useTransition } from "react";
import { toast } from "sonner";

import { useFocusAfterDeletion } from "@/shared/feedback/use-focus-after-deletion";
import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import { RegistrationButton } from "../../gst-registration/components/registration-button";
import { deleteLetter, type LetterDeletion } from "../server/actions";

import { alreadyDeleted, deleteLetterLabel, letterDeletion } from "./letter-text";

export type LetterRefusal = Extract<LetterDeletion, { done: false }>;

// Focus returns to Delete when the confirmation closes, so a refusal shows beside the button that has it; a deleted LUT leaves
// the list with its button, so focus moves to the list's heading.
export function DeleteLetterAction({
  financialYear,
  focusAfterDeleteId,
  onRefusal,
}: {
  financialYear: string;
  focusAfterDeleteId: string;
  onRefusal: (refusal: LetterRefusal | undefined) => void;
}) {
  const [pending, startDeletion] = useTransition();
  const focusAfterDeletion = useFocusAfterDeletion(focusAfterDeleteId);
  const question = letterDeletion(financialYear);

  const remove = () => {
    onRefusal(undefined);
    startDeletion(async () => {
      const outcome = await settledDeletion(financialYear);
      if (!outcome.done) {
        onRefusal(outcome);
        return;
      }
      focusAfterDeletion();
      if (outcome.alreadyDeleted) toast.info(question.gone, { description: alreadyDeleted });
      else toast.success(question.done);
    });
  };

  return (
    <ConfirmDialog
      trigger={
        <RegistrationButton
          pending={pending}
          icon={Trash2Icon}
          variant="ghost"
          size="sm"
          aria-label={deleteLetterLabel(financialYear)}
          data-testid="letter-delete"
        >
          <span className="max-sm:sr-only">Delete</span>
        </RegistrationButton>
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

async function settledDeletion(financialYear: string): Promise<LetterDeletion> {
  try {
    return await deleteLetter(financialYear);
  } catch (error) {
    unstable_rethrow(error);
    const failed = rejectedActionState(error, unstable_isUnrecognizedActionError);
    return { done: false, message: failed.message, reference: failed.reference };
  }
}
