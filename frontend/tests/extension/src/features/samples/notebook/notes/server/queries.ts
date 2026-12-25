import "server-only";

import type { PagedResponseOfNoteResponse } from "@dewiride/erp-api-client";
import { unstable_rethrow } from "next/navigation";

import { callApi } from "@/shared/api/client";
import type { ListApiParameters } from "@/shared/lists/list-api";

export type NotesRead =
  | { readonly status: "read"; readonly list: PagedResponseOfNoteResponse }
  | { readonly status: "failed"; readonly reason: unknown };

export async function readNotes({ filter, ...page }: ListApiParameters): Promise<NotesRead> {
  try {
    const queryParameters = filter === undefined ? page : { ...page, filter };
    return {
      status: "read",
      list: await callApi((client) => client.api.samples.notebook.notes.get({ queryParameters })),
    };
  } catch (error) {
    unstable_rethrow(error);
    return { status: "failed", reason: error };
  }
}
