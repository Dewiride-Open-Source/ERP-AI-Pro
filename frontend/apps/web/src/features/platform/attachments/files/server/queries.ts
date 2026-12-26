import "server-only";

import { cache } from "react";

import { callApi } from "@/shared/api/client";
import type { ListApiParameters } from "@/shared/lists/list-api";

import type { UploadLimits } from "../components/upload-text";

const attachmentsPage = cache((page: number, pageSize: number, sort: string, filter: string | undefined) =>
  callApi((client) =>
    client.api.platform.attachments.get({
      queryParameters: filter === undefined ? { page, pageSize, sort } : { page, pageSize, sort, filter },
    }),
  ),
);

export function getAttachments({ page, pageSize, sort, filter }: ListApiParameters) {
  return attachmentsPage(page, pageSize, sort, filter);
}

export const getUploadPolicy = cache(async (): Promise<UploadLimits> => {
  const policy = await callApi((client) => client.api.platform.attachments.policy.get());
  return { maxSizeBytes: policy.maxSizeBytes ?? 0, contentTypes: policy.allowedContentTypes ?? [] };
});
