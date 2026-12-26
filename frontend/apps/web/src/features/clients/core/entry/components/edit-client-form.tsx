"use client";

import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback } from "react";
import { FormProvider } from "react-hook-form";
import { toast } from "sonner";

import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";

import { clientsNavigation } from "../../nav";
import { changeClientSchema, type ChangeClientValues } from "../forms/client.schema";
import { changeClient } from "../server/actions";

import { ClientFields } from "./client-fields";

// The client's page takes the form's place in the history, so Back leads to where the change started, a page the Server
// Function's refresh has the browser read again.
export function EditClientForm({
  labelledBy,
  clientName,
  defaultValues,
}: {
  labelledBy: string;
  clientName: string;
  defaultValues: ChangeClientValues;
}) {
  const router = useRouter();
  const clientPath = `${clientsNavigation.basePath}/${defaultValues.id}` as const;
  const action = useCallback<FormAction<ChangeClientValues>>(
    async (previous, submission) => {
      const answer = await changeClient(previous, submission);
      if (answer.status === "succeeded") {
        toast.success(`Saved the details of ${clientName}.`);
        router.replace(clientPath);
      }
      return answer;
    },
    [clientName, clientPath, router],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: changeClientSchema,
    action,
    defaultValues,
  });

  return (
    <FormProvider {...form}>
      <form
        noValidate
        method="post"
        onSubmit={onSubmit}
        aria-labelledby={labelledBy}
        data-testid="edit-client-form"
        className="grid min-w-0 gap-6"
      >
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <ClientFields fieldId={fieldId} />
        <div className="flex flex-wrap items-center gap-3">
          <SubmitButton pending={pending} ready={ready} data-testid="edit-client-save">
            Save changes
          </SubmitButton>
          <Button asChild variant="outline">
            <Link href={clientPath}>Cancel</Link>
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
