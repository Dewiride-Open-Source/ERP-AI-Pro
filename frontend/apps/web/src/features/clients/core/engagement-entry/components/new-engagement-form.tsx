"use client";

import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { FieldDescription, FieldLegend, FieldSet } from "@dewiride/erp-ui/components/ui/field";
import { keepFocus } from "@dewiride/erp-ui/lib/pointer/keep-focus";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useMemo, useState } from "react";
import { FormProvider } from "react-hook-form";
import { toast } from "sonner";

import {
  ChosenFiles,
  storeRecordFiles,
  type ChosenFile,
  type UploadLimits,
} from "@/features/platform/attachments";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";

import { clientPath } from "../../clients/components/client-paths";
import { engagementFiles, engagementPath } from "../../engagements/components/engagement-paths";
import { newEngagementSchema, type EngagementValues } from "../forms/engagement.schema";
import { createEngagement } from "../server/actions";

import { EngagementFields, type EngagementChoices } from "./engagement-fields";

// The page of the added contract takes the form's place in the history, so Back leads to where the adding started, a page the
// Server Function's refresh has the browser read again. The files are stored after the action has ended, because React holds
// every navigation back until it has, and the person would be kept on the form for as long as the uploads take.
export function NewEngagementForm({
  labelledBy,
  choices,
  fileLimits,
  defaultValues,
}: {
  labelledBy: string;
  choices: EngagementChoices;
  fileLimits: UploadLimits | undefined;
  defaultValues: EngagementValues;
}) {
  const router = useRouter();
  const { clientId } = defaultValues;
  const { style } = choices;
  const schema = useMemo(() => newEngagementSchema(style), [style]);
  const [files, setFiles] = useState<readonly ChosenFile[]>([]);
  const action = useCallback<FormAction<EngagementValues>>(
    async (previous, submission) => {
      const answer = await createEngagement(previous, submission);
      if (answer.status !== "succeeded") return answer;

      const { engagementId, engagementName } = answer;
      toast.success(`Added ${engagementName}.`);
      router.replace(engagementPath(clientId, engagementId));
      void storeRecordFiles(
        engagementFiles(engagementId),
        files.map(({ file }) => file),
        () => router.refresh(),
      );
      return answer;
    },
    [clientId, files, router],
  );
  const { form, pending, ready, onSubmit, alertRef, alert, fieldId } = useActionForm({
    schema,
    action,
    defaultValues,
    idempotent: true,
  });

  return (
    <FormProvider {...form}>
      <form
        noValidate
        method="post"
        onSubmit={onSubmit}
        aria-labelledby={labelledBy}
        data-testid="new-engagement-form"
        className="grid min-w-0 gap-6"
      >
        {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
        <EngagementFields
          choices={choices}
          files={
            fileLimits === undefined ? null : (
              <FieldSet className="min-w-0 gap-2">
                <FieldLegend variant="label">Signed agreement</FieldLegend>
                <FieldDescription>Optional. The files are stored with the contract.</FieldDescription>
                <ChosenFiles limits={fileLimits} files={files} onFilesChange={setFiles} saving={pending} />
              </FieldSet>
            )
          }
          fieldId={fieldId}
        />
        <div className="flex flex-wrap items-center gap-3">
          <SubmitButton pending={pending} ready={ready} data-testid="new-engagement-save">
            Add the contract
          </SubmitButton>
          <Button asChild variant="outline" onMouseDown={keepFocus}>
            <Link href={clientPath(clientId)}>Cancel</Link>
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
