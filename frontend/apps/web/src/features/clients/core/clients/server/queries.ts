import "server-only";

import { cache } from "react";

import { callApi } from "@/shared/api/client";
import type { ListApiParameters } from "@/shared/lists/list-api";

const clientsPage = cache((page: number, pageSize: number, sort: string, filter: string | undefined) =>
  callApi((client) =>
    client.api.clients.core.clients.get({
      queryParameters: filter === undefined ? { page, pageSize, sort } : { page, pageSize, sort, filter },
    }),
  ),
);

export function getClients({ page, pageSize, sort, filter }: ListApiParameters) {
  return clientsPage(page, pageSize, sort, filter);
}
