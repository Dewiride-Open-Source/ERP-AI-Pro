import type { AttachmentResponse } from "@dewiride/erp-api-client";

import { formatDateTimeIst } from "@/shared/format/dates";
import { formatBytes } from "@/shared/format/sizes";

import { contentTypeLabel } from "../../files/components/content-types.ts";

// The type is the change key of the record's kind, such as clients.core.engagements.
export interface FileRecord {
  readonly type: string;
  readonly id: string;
}

export interface RecordFile {
  readonly id: string;
  readonly fileName: string;
  readonly about: string;
}

export const fileAlreadyDeleted = "It had already been deleted.";

export function recordFilesPath({ type, id }: FileRecord): `/${string}` {
  return `/platform/attachments/records/${type}/${id}/files`;
}

export function recordFiles(attachments: readonly AttachmentResponse[]): RecordFile[] {
  return attachments.flatMap(({ id, fileName, contentType, sizeBytes, createdAt }) =>
    id && fileName
      ? [
          {
            id,
            fileName,
            about: [
              contentTypeLabel(contentType),
              ...(typeof sizeBytes === "number" ? [formatBytes(sizeBytes)] : []),
              ...(createdAt ? [`added ${formatDateTimeIst(createdAt)}`] : []),
            ].join(" · "),
          },
        ]
      : [],
  );
}

export function chosenCountText(count: number): string {
  if (count === 0) return "No file is chosen.";
  return count === 1 ? "1 file is chosen." : `${count} files are chosen.`;
}

export function storingText(fileName: string, number: number, count: number): string {
  return count === 1 ? `Storing ${fileName}…` : `Storing file ${number} of ${count}…`;
}

// Nothing when none of the files could be stored, because each of those has a message of its own.
export function storedText(storedNames: readonly string[], count: number): string | undefined {
  const [name] = storedNames;
  if (name === undefined) return undefined;
  if (count === 1) return `Stored ${name}.`;
  return storedNames.length === count
    ? `Stored ${count} files.`
    : `Stored ${storedNames.length} of ${count} files.`;
}
