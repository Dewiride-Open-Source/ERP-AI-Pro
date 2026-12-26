import type { FileRejection } from "@dewiride/erp-ui/components/upload/file-drop-zone";

import { formatBytes } from "@/shared/format/sizes";

import { contentTypeLabel } from "./content-types.ts";

export interface UploadLimits {
  readonly maxSizeBytes: number;
  readonly contentTypes: readonly string[];
}

export function limitsText({ maxSizeBytes, contentTypes }: UploadLimits): string {
  const types = [...new Set(contentTypes.map(contentTypeLabel))].join(", ");
  return `${types}; up to ${formatBytes(maxSizeBytes)}.`;
}

export function rejectionMessage(reason: FileRejection, maxSizeBytes: number): string {
  switch (reason) {
    case "empty":
      return "the file is empty.";
    case "too-large":
      return `the file is larger than ${formatBytes(maxSizeBytes)}.`;
    case "unsupported-type":
      return "files of this type cannot be uploaded.";
  }
}
