import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";

import { clientGone, type ActionQuestion } from "../../details/components/client-action-text.ts";

export const engagementDeletionProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Someone else changed this contract at the same moment. Try again.",
  "client.not-found": clientGone,
};

export function engagementDeletion(name: string, ended: boolean): ActionQuestion {
  const instead = ended ? "" : " When the contract is over, give it a last day instead.";
  return {
    title: `Delete ${name}?`,
    description: `Delete a contract that was added by mistake; it leaves the client's page for good, with its amounts and files.${instead}`,
    confirm: "Delete",
    cancel: "Keep the contract",
    done: `Deleted ${name}.`,
  };
}
