import { notFound } from "next/navigation";

import { readDesignationChoices, readOwnRecord } from "@/features/identity/users";
import { readRecordFileLimits } from "@/features/platform/attachments";
import { rupees } from "@/shared/format/money";

import { getClient } from "../../details/server/queries";
import { engagementsTitle } from "../../engagements/components/engagement-text";
import { EngagementUnavailable } from "../../engagements/components/engagement-unavailable";
import { newEngagementValues } from "../forms/engagement.schema";
import { readAmountStyle } from "../server/queries";

import { NewEngagementForm } from "./new-engagement-form";

export const newEngagementTitle = "Add a contract";

const headingId = "new-engagement-heading";

// The person who adds the contract is filled in as the one responsible for it, when they have a record of their own.
export async function NewEngagement({ clientId }: { clientId: string }) {
  const read = await getClient(clientId);
  if (read.status === "missing") notFound();
  if (read.status === "failed") {
    return (
      <EngagementUnavailable
        title={newEngagementTitle}
        message="This client's details are not available."
        reason={read.reason}
      />
    );
  }

  const { client } = read;
  const currency = client.currency ?? rupees;
  const [style, designations, own, fileLimits] = await Promise.all([
    readAmountStyle(currency),
    readDesignationChoices(),
    readOwnRecord(),
    readRecordFileLimits(),
  ]);

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{engagementsTitle}</p>
        <h1 id={headingId} className="text-title wrap-anywhere">
          Add a contract for {client.legalName || "this client"}
        </h1>
      </header>

      <NewEngagementForm
        labelledBy={headingId}
        choices={{
          currency,
          style,
          designations,
          responsible: own === undefined ? undefined : { value: own.id, label: own.name },
        }}
        fileLimits={fileLimits}
        defaultValues={newEngagementValues(client.id ?? clientId, own?.id)}
      />
    </div>
  );
}
