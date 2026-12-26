import type { AttachmentResponse } from "@dewiride/erp-api-client";
import { toast } from "sonner";

import { ApiError, apiErrorMessage } from "@/shared/api/problem-details";
import { uploadFile } from "@/shared/api/upload";
import { showFailureToast } from "@/shared/feedback/failure-toast";

import { recordFilesPath, storedText, storingText, type FileRecord } from "./record-file-text";

// Stores the files a form kept until its record was saved, while the person goes on: a note says how far it is on whichever page
// they are by then. One file goes after the other, because the API takes only a few uploads at once from everybody together, and
// one that is refused does not keep the others from being stored.
export async function storeRecordFiles(
  record: FileRecord,
  files: readonly File[],
  onStored: () => void,
): Promise<void> {
  if (files.length === 0) return;

  const note = `record-files-${record.id}`;
  const stored: string[] = [];
  // The open page alone holds the files, so the browser asks before it is closed or reloaded, which would lose the rest.
  const askBeforeLeaving = (event: BeforeUnloadEvent) => event.preventDefault();
  window.addEventListener("beforeunload", askBeforeLeaving);
  for (const [index, file] of files.entries()) {
    toast.loading(storingText(file.name, index + 1, files.length), { id: note });
    try {
      await uploadFile<AttachmentResponse>(recordFilesPath(record), file, () => undefined);
      stored.push(file.name);
      onStored();
    } catch (error) {
      showFailureToast(
        `${file.name} was not stored.`,
        error instanceof ApiError ? apiErrorMessage(error) : "The upload failed.",
      );
    }
  }

  window.removeEventListener("beforeunload", askBeforeLeaving);

  const outcome = storedText(stored, files.length);
  if (outcome === undefined) toast.dismiss(note);
  else toast.success(outcome, { id: note });
}
