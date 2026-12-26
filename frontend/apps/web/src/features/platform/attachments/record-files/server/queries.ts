import "server-only";

import type { AttachmentResponse } from "@dewiride/erp-api-client";
import { cache } from "react";

import { callApi } from "@/shared/api/client";
import { everyPage } from "@/shared/api/paging/every-page";

const filesPageSize = 200;

export const listRecordFiles = cache((recordType: string, recordId: string): Promise<AttachmentResponse[]> =>
  everyPage((page) =>
    callApi((client) =>
      client.api.platform.attachments.records
        .byRecordType(recordType)
        .byRecordId(recordId)
        .files.get({ queryParameters: { page, pageSize: filesPageSize, sort: "createdAt:desc" } }),
    ),
  ),
);
