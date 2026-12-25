import "server-only";

import type { ClientResponse } from "@dewiride/erp-api-client";
import { unstable_rethrow } from "next/navigation";
import { cache } from "react";
import { z } from "zod";

import { callApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";

export type ClientRead =
  | { readonly status: "read"; readonly client: ClientResponse }
  | { readonly status: "missing" }
  | { readonly status: "failed"; readonly reason: unknown };

const clientId = z.uuid();

export const getClient = cache(async (id: string): Promise<ClientRead> => {
  if (!clientId.safeParse(id).success) return { status: "missing" };
  try {
    return {
      status: "read",
      client: await callApi((client) => client.api.clients.core.clients.byId(id).get()),
    };
  } catch (error) {
    unstable_rethrow(error);
    return error instanceof ApiError && error.status === 404
      ? { status: "missing" }
      : { status: "failed", reason: error };
  }
});
