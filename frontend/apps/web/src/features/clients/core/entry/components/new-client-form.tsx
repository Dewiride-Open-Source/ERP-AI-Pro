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

import { clientPath } from "../../clients/components/client-paths";
import { clientsNavigation } from "../../nav";
import { newClientSchema, newClientValues, type ClientValues } from "../forms/client.schema";
import { createClient } from "../server/actions";

import { ClientFields } from "./client-fields";

// The added client's page takes the form's place in the history, so Back leads to where the adding started, a page the Server
// Function's refresh has the browser read again.
export function NewClientForm({ labelledBy }: { labelledBy: string }) {
  const router = useRouter();
  const action = useCallback<FormAction<ClientValues>>(
    async (previous, submission) => {
      const answer = await createClient(previous, submission);
      if (answer.status === "succeeded") {
        toast.success(`Added ${answer.clientName}.`);
        router.replace(clientPath(answer.clientId));
      }
      return answer;
    },
    [router],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema: newClientSchema,
    action,
    defaultValues: newClientValues,
    idempotent: true,
  });

  return (
    <FormProvider {...form}>
      <form
        noValidate
        method="post"
        onSubmit={onSubmit}
        aria-labelledby={labelledBy}
        data-testid="new-client-form"
        className="grid min-w-0 gap-6"
      >
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <ClientFields fieldId={fieldId} />
        <div className="flex flex-wrap items-center gap-3">
          <SubmitButton pending={pending} ready={ready} data-testid="new-client-save">
            Add the client
          </SubmitButton>
          <Button asChild variant="outline">
            <Link href={clientsNavigation.basePath}>Cancel</Link>
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
