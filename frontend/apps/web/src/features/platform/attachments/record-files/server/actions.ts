"use server";

import type { ErpApiClient } from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { callApi, sendApi } from "@/shared/api/client";
import { ApiError, apiErrorMessage } from "@/shared/api/problem-details";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";

import type { DownloadLinkResult } from "../../files/server/actions";
import type { FileRecord } from "../components/record-file-text";

export type FileDeletionOutcome =
  | { readonly done: true; readonly alreadyDeleted: boolean }
  | { readonly done: false; readonly message: string };

const fileOfRecord = z.object({
  type: z
    .string()
    .max(128)
    .regex(/^[a-z0-9-]+(?:\.[a-z0-9-]+){2}$/),
  recordId: z.uuid(),
  id: z.uuid(),
});

const fileNotFound = "attachment.not-found";

export async function createRecordFileLink(record: FileRecord, id: string): Promise<DownloadLinkResult> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "platform.attachments.record-files.use"))
    return { error: formMessages.forbidden };
  const parsed = fileOfRecord.safeParse({ type: record.type, recordId: record.id, id });
  if (!parsed.success) return { error: "That file does not exist." };

  try {
    const link = await callApi((client) => fileOf(client, parsed.data).downloadLinks.post());
    return link.url ? { url: link.url } : { error: "The API returned no download link." };
  } catch (error) {
    unstable_rethrow(error);
    return { error: describe(error) };
  }
}

// A file somebody else deleted first counts as deleted; the refreshed page then leaves it out either way.
export async function deleteRecordFile(record: FileRecord, id: string): Promise<FileDeletionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "platform.attachments.record-files.use"))
    return { done: false, message: formMessages.forbidden };
  const parsed = fileOfRecord.safeParse({ type: record.type, recordId: record.id, id });
  if (!parsed.success) return { done: false, message: "That file does not exist." };

  let alreadyDeleted = false;
  try {
    await sendApi((client) => fileOf(client, parsed.data).delete());
  } catch (error) {
    unstable_rethrow(error);
    if (!(error instanceof ApiError && error.problem.code === fileNotFound))
      return { done: false, message: describe(error) };
    alreadyDeleted = true;
  }
  refresh();
  return { done: true, alreadyDeleted };
}

function fileOf(client: ErpApiClient, { type, recordId, id }: z.output<typeof fileOfRecord>) {
  return client.api.platform.attachments.records.byRecordType(type).byRecordId(recordId).files.byId(id);
}

function describe(error: unknown): string {
  return error instanceof ApiError ? apiErrorMessage(error) : "The API did not respond.";
}
