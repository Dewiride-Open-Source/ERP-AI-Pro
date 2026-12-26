"use client";

import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { Spinner } from "@dewiride/erp-ui/components/ui/spinner";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { DownloadIcon, FileTextIcon, Trash2Icon, type LucideIcon } from "lucide-react";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import { useState, useTransition, type ComponentProps } from "react";
import { toast } from "sonner";

import { useFocusAfterDeletion } from "@/shared/feedback/use-focus-after-deletion";
import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import { downloadWithoutLeavingPage } from "../../files/components/download";
import { createRecordFileLink, deleteRecordFile } from "../server/actions";

import { fileAlreadyDeleted, type FileRecord, type RecordFile } from "./record-file-text";

export function RecordFileItem({
  record,
  file,
  canChange,
  focusAfterDeleteId,
}: {
  record: FileRecord;
  file: RecordFile;
  canChange: boolean;
  focusAfterDeleteId: string;
}) {
  const { id, fileName, about } = file;
  const [downloading, startDownload] = useTransition();
  const [deleting, startDeletion] = useTransition();
  const [error, setError] = useState<string>();
  const focusAfterDeletion = useFocusAfterDeletion(focusAfterDeleteId);

  const download = () => {
    setError(undefined);
    startDownload(async () => {
      const link = await settled(() => createRecordFileLink(record, id));
      if ("url" in link) downloadWithoutLeavingPage(link.url, fileName);
      else setError(link.error);
    });
  };

  const remove = () => {
    setError(undefined);
    startDeletion(async () => {
      const outcome = await settled(() => deleteRecordFile(record, id));
      if ("error" in outcome) setError(outcome.error);
      else if (!outcome.done) setError(outcome.message);
      else {
        focusAfterDeletion();
        if (outcome.alreadyDeleted)
          toast.info(`${fileName} is no longer stored.`, { description: fileAlreadyDeleted });
        else toast.success(`Deleted ${fileName}.`);
      }
    });
  };

  return (
    <li className="grid min-w-0 gap-2 rounded-lg border bg-card p-3" data-testid="record-file">
      <div className="flex min-w-0 items-start gap-3">
        <FileTextIcon className="mt-0.5 size-4 shrink-0 text-muted-foreground" aria-hidden />
        <div className="min-w-0 flex-1">
          <p className="font-medium wrap-anywhere" data-testid="record-file-name">
            {fileName}
          </p>
          <p className="text-sm text-muted-foreground">{about}</p>
        </div>
        <div className="flex shrink-0 items-center gap-1">
          <FileButton
            icon={DownloadIcon}
            pending={downloading}
            aria-label={`Download ${fileName}`}
            data-testid="record-file-download"
            onClick={download}
          >
            Download
          </FileButton>
          {canChange ? (
            <ConfirmDialog
              trigger={
                <FileButton
                  icon={Trash2Icon}
                  pending={deleting}
                  aria-label={`Delete ${fileName}`}
                  data-testid="record-file-delete"
                >
                  Delete
                </FileButton>
              }
              title={`Delete ${fileName}?`}
              description="The file leaves this page for good, and the links that download it stop working."
              cancelLabel="Keep the file"
              confirmLabel="Delete"
              tone="destructive"
              onConfirm={remove}
            />
          ) : null}
        </div>
      </div>
      {error === undefined ? null : (
        <p role="alert" className="text-sm text-destructive" data-testid="record-file-error">
          {error}
        </p>
      )}
    </li>
  );
}

// While its action runs the button keeps the focus and refuses a second press.
function FileButton({
  icon: Icon,
  pending,
  onClick,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, "type" | "disabled" | "variant" | "size"> & {
  icon: LucideIcon;
  pending: boolean;
}) {
  const hydrated = useHydrated();

  return (
    <Button
      {...props}
      type="button"
      variant="ghost"
      size="sm"
      disabled={!hydrated}
      aria-disabled={pending || undefined}
      aria-busy={pending || undefined}
      data-hydrating={hydrated ? undefined : ""}
      className="aria-disabled:opacity-50"
      onClick={(event) => {
        if (pending) {
          event.preventDefault();
          return;
        }
        onClick?.(event);
      }}
    >
      {pending ? <Spinner aria-hidden="true" /> : <Icon aria-hidden />}
      <span className="max-sm:sr-only">{children}</span>
    </Button>
  );
}

async function settled<T>(action: () => Promise<T>): Promise<T | { readonly error: string }> {
  try {
    return await action();
  } catch (error) {
    unstable_rethrow(error);
    return { error: rejectedActionState(error, unstable_isUnrecognizedActionError).message };
  }
}
