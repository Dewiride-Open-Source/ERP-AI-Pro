"use server";

import { unstable_rethrow } from "next/navigation";

import { sendApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";

import {
  pageOutOfDate,
  refusedOutcome,
  type ClientDeletionOutcome,
} from "../../details/components/client-action-text";
import { engagementIdSchema } from "../../engagement-entry/forms/engagement.schema";
import { clientIdSchema } from "../../entry/forms/client.schema";
import { engagementDeletionProblemMessages } from "../components/engagement-action-text";

const engagementNotFound = "engagement.not-found";

// A contract someone else deleted first counts as deleted.
export async function deleteEngagement(
  clientId: string,
  engagementId: string,
): Promise<ClientDeletionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change"))
    return { done: false, message: formMessages.forbidden };
  const client = clientIdSchema.safeParse(clientId);
  const engagement = engagementIdSchema.safeParse(engagementId);
  if (!client.success || !engagement.success) return { done: false, message: pageOutOfDate };

  try {
    await sendApi((api) =>
      api.api.clients.core.clients.byId(client.data).engagements.byEngagementId(engagement.data).delete(),
    );
  } catch (error) {
    unstable_rethrow(error);
    if (error instanceof ApiError && error.problem.code === engagementNotFound) {
      return { done: true, alreadyDeleted: true };
    }
    return refusedOutcome(problemToFormState(error, { messages: engagementDeletionProblemMessages }));
  }
  return { done: true, alreadyDeleted: false };
}
