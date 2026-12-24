import "server-only";

import { cache } from "react";

import { callApi } from "@/shared/api/client";
import type { ListApiParameters } from "@/shared/lists/list-api";

export const getEmailDelivery = cache(() => callApi((client) => client.api.platform.email.delivery.get()));

const emailsPage = cache((page: number, pageSize: number, sort: string, filter: string | undefined) =>
  callApi((client) =>
    client.api.platform.email.messages.get({
      queryParameters: filter === undefined ? { page, pageSize, sort } : { page, pageSize, sort, filter },
    }),
  ),
);

export function getEmails({ page, pageSize, sort, filter }: ListApiParameters) {
  return emailsPage(page, pageSize, sort, filter);
}
