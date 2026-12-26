import "server-only";

import type { EngagementResponse, EngagementSummaryResponse } from "@dewiride/erp-api-client";
import { unstable_rethrow } from "next/navigation";
import { cache } from "react";
import { z } from "zod";

import { callApi } from "@/shared/api/client";
import { everyPage } from "@/shared/api/paging/every-page";
import { ApiError } from "@/shared/api/problem-details";

export type EngagementRead =
  | { readonly status: "read"; readonly engagement: EngagementResponse }
  | { readonly status: "missing" }
  | { readonly status: "failed"; readonly reason: unknown };

const engagementsPageSize = 200;

const recordId = z.uuid();

// Running contracts first, then what has not started, then what has ended, each with the latest start on top.
export const listEngagements = cache((clientId: string): Promise<EngagementSummaryResponse[]> =>
  everyPage((page) =>
    callApi((client) =>
      client.api.clients.core.clients.byId(clientId).engagements.get({
        queryParameters: { page, pageSize: engagementsPageSize, sort: "state:asc,startsOn:desc" },
      }),
    ),
  ),
);

export const getEngagement = cache(
  async (clientId: string, engagementId: string): Promise<EngagementRead> => {
    if (!recordId.safeParse(clientId).success || !recordId.safeParse(engagementId).success) {
      return { status: "missing" };
    }
    try {
      return {
        status: "read",
        engagement: await callApi((client) =>
          client.api.clients.core.clients.byId(clientId).engagements.byEngagementId(engagementId).get(),
        ),
      };
    } catch (error) {
      unstable_rethrow(error);
      return error instanceof ApiError && error.status === 404
        ? { status: "missing" }
        : { status: "failed", reason: error };
    }
  },
);
