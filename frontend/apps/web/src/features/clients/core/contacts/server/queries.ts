import "server-only";

import type { ContactResponse } from "@dewiride/erp-api-client";
import { cache } from "react";

import { callApi } from "@/shared/api/client";
import { everyPage } from "@/shared/api/paging/every-page";

const contactsPageSize = 200;

export const listContacts = cache((clientId: string): Promise<ContactResponse[]> =>
  everyPage((page) =>
    callApi((client) =>
      client.api.clients.core.clients.byId(clientId).contacts.get({
        queryParameters: { page, pageSize: contactsPageSize, sort: "name:asc" },
      }),
    ),
  ),
);
