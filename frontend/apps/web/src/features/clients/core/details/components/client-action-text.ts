import type { ClientStatus } from "@dewiride/erp-api-client";

import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import type { FailedFormState, InvalidFormState } from "@/shared/forms/state/form-state";

export type ClientActionRefusal = {
  readonly done: false;
  readonly message: string;
  readonly reference?: string | undefined;
};

export type ClientStatusOutcome = { readonly done: true } | ClientActionRefusal;

export type ClientDeletionOutcome =
  { readonly done: true; readonly alreadyDeleted: boolean } | ClientActionRefusal;

export interface ActionQuestion {
  readonly title: string;
  readonly description: string;
  readonly confirm: string;
  readonly cancel: string;
  readonly done: string;
}

export interface StatusChange extends ActionQuestion {
  readonly to: ClientStatus;
  readonly action: string;
}

export const pageOutOfDate = "This page is out of date. Reload the page, then try again.";

export const clientGone = "This client no longer exists.";

export const alreadyDeleted = "It had already been deleted.";

export const statusProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this client after the page was loaded. Reload the page, then try again.",
  "client.not-found": clientGone,
};

export const deletionProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Someone else changed this client at the same moment. Try again.",
};

export function statusChange(status: ClientStatus, name: string): StatusChange {
  if (status === "inactive") {
    return {
      to: "active",
      action: "Make active",
      title: `Make ${name} active again?`,
      description: "Do this when the company works for this client again. Its details stay as they are.",
      confirm: "Make active",
      cancel: "Keep it inactive",
      done: `${name} is active again.`,
    };
  }
  return {
    to: "inactive",
    action: "Make inactive",
    title: `Make ${name} inactive?`,
    description:
      "Do this when the company does no more work for this client. It stays in the list with its details, and you can make it active again.",
    confirm: "Make inactive",
    cancel: "Keep it active",
    done: `${name} is inactive now.`,
  };
}

export function deletion(name: string, status: ClientStatus | undefined): ActionQuestion {
  const instead =
    status === "inactive" ? "" : " When the company does no more work for it, make it inactive instead.";
  return {
    title: `Delete ${name}?`,
    description: `Delete a client that was added by mistake; it leaves the list for good, with its contacts and contracts.${instead}`,
    confirm: "Delete",
    cancel: "Keep the client",
    done: `Deleted ${name}.`,
  };
}

export function goneFromList(name: string): string {
  return `${name} is not in the list any more.`;
}

// An action's request is built from what the page shows, so a request the API finds malformed means the page is out of date.
export function refusedOutcome(state: InvalidFormState | FailedFormState): ClientActionRefusal {
  return state.status === "failed"
    ? { done: false, message: state.message, reference: state.reference }
    : { done: false, message: pageOutOfDate };
}
