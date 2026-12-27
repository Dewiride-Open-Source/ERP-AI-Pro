"use server";

import type {
  CheckedClientImportResponse,
  CreateClientRequest,
  ImportedClientsResponse,
} from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";

import { callApi } from "@/shared/api/client";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { parseSubmission } from "@/shared/forms/schemas/parse-submission";
import {
  formFailed,
  type FailedFormState,
  type FormState,
  type InvalidFormState,
  type SucceededFormState,
} from "@/shared/forms/state/form-state";

import { clientRequest } from "../../entry/forms/client.schema";
import type { ClientImportCheck } from "../components/checked-clients-file";
import {
  importClientsProblemMessages,
  importClientsSchema,
  type ImportedClientDetails,
} from "../forms/client-import.schema";

export type ClientImportCheckAnswer =
  | ({ readonly status: "checked" } & ClientImportCheck)
  | { readonly status: "refused"; readonly message: string; readonly reference?: string | undefined };

export type ClientImportAnswer =
  | InvalidFormState
  | FailedFormState
  | (SucceededFormState & { readonly added: number; readonly known: number });

// Nothing is stored here: the answer says which of the clients are there already and what is wrong with the others.
export async function checkClientImport(clients: unknown): Promise<ClientImportCheckAnswer> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.create"))
    return { status: "refused", message: formMessages.forbidden };
  const parsed = await parseSubmission(importClientsSchema, { values: { clients } });
  if (!parsed.ok) return notChecked(parsed.state);

  let check: CheckedClientImportResponse;
  try {
    check = await callApi((client) =>
      client.api.clients.core.clients.imports.check.post({
        clients: parsed.data.clients.map(importedRequest),
      }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return notChecked(problemToFormState(error));
  }
  return {
    status: "checked",
    known: (check.known ?? []).map(({ row, legalName }) => ({ row: row ?? -1, legalName: legalName ?? "" })),
    problems: (check.problems ?? []).map(({ row, member, message }) => ({
      row: row ?? -1,
      member: member ?? "",
      message: message ?? "",
    })),
  };
}

export async function importClients(_previous: FormState, submission: unknown): Promise<ClientImportAnswer> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.create")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(importClientsSchema, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  let imported: ImportedClientsResponse;
  try {
    imported = await callApi((client) =>
      client.api.clients.core.clients.imports.post(
        { clients: parsed.data.clients.map(importedRequest) },
        { headers: { "Idempotency-Key": parsed.idempotencyKey } },
      ),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: importClientsProblemMessages });
  }
  refresh();
  return { status: "succeeded", added: imported.added ?? 0, known: imported.known ?? 0 };
}

// The generated client writes a choice that is null as the text "null", which the API refuses, so a client without one is sent
// without the member.
function importedRequest(details: ImportedClientDetails): CreateClientRequest {
  const { taxDeduction } = details;
  return { ...clientRequest(details), ...(taxDeduction === undefined ? {} : { taxDeduction }) };
}

function notChecked(state: InvalidFormState | FailedFormState): ClientImportCheckAnswer {
  return state.status === "failed"
    ? { status: "refused", message: state.message, reference: state.reference }
    : { status: "refused", message: formMessages.pageOutOfDate };
}
