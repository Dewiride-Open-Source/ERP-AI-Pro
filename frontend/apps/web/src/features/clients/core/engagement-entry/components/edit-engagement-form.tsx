"use client";

import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { keepFocus } from "@dewiride/erp-ui/lib/pointer/keep-focus";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useMemo } from "react";
import { FormProvider } from "react-hook-form";
import { toast } from "sonner";

import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";

import { engagementPath } from "../../engagements/components/engagement-paths";
import { changeEngagementSchema, type ChangeEngagementValues } from "../forms/engagement.schema";
import { changeEngagement } from "../server/actions";

import { EngagementFields, type EngagementChoices } from "./engagement-fields";

// The page of the contract takes the form's place in the history, so Back leads to where the change started, a page the Server
// Function's refresh has the browser read again.
export function EditEngagementForm({
  labelledBy,
  engagementName,
  choices,
  defaultValues,
}: {
  labelledBy: string;
  engagementName: string;
  choices: EngagementChoices;
  defaultValues: ChangeEngagementValues;
}) {
  const router = useRouter();
  const { style } = choices;
  const schema = useMemo(() => changeEngagementSchema(style), [style]);
  const contractPath = engagementPath(defaultValues.clientId, defaultValues.id);
  const action = useCallback<FormAction<ChangeEngagementValues>>(
    async (previous, submission) => {
      const answer = await changeEngagement(previous, submission);
      if (answer.status === "succeeded") {
        toast.success(`Saved the details of ${engagementName}.`);
        router.replace(contractPath);
      }
      return answer;
    },
    [contractPath, engagementName, router],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema,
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
        data-testid="edit-engagement-form"
        className="grid min-w-0 gap-6"
      >
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <EngagementFields
          choices={choices}
          files={
            <p className="text-sm text-muted-foreground">
              The files of the signed agreement are added and removed on the page of the contract.
            </p>
          }
          fieldId={fieldId}
        />
        <div className="flex flex-wrap items-center gap-3">
          <SubmitButton pending={pending} ready={ready} data-testid="edit-engagement-save">
            Save changes
          </SubmitButton>
          <Button asChild variant="outline" onMouseDown={keepFocus}>
            <Link href={contractPath}>Cancel</Link>
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
