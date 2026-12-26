import { notFound } from "next/navigation";

import { readDesignationChoices } from "@/features/identity/users";
import { rupees } from "@/shared/format/money";

import { engagementsTitle, nobodyResponsible } from "../../engagements/components/engagement-text";
import { EngagementUnavailable } from "../../engagements/components/engagement-unavailable";
import { getEngagement } from "../../engagements/server/queries";
import { changeEngagementValues } from "../forms/engagement.schema";
import { readAmountStyle } from "../server/queries";

import { EditEngagementForm } from "./edit-engagement-form";
import { editEngagementTitle } from "./edit-engagement-page-title";

const headingId = "edit-engagement-heading";

// The amounts stay in the currency the contract was agreed in, whatever the client's is by now, and its designations and the
// person responsible stay choices although they may have been deleted since.
export async function EditEngagement({ clientId, engagementId }: { clientId: string; engagementId: string }) {
  const read = await getEngagement(clientId, engagementId);
  if (read.status === "missing") notFound();
  if (read.status === "failed") {
    return (
      <EngagementUnavailable
        title={editEngagementTitle}
        message="The details of this contract are not available."
        reason={read.reason}
      />
    );
  }

  const { engagement } = read;
  const name = engagement.name || "this contract";
  const currency = engagement.currency ?? rupees;
  const { responsibleId, responsibleName } = engagement;
  const [style, designations] = await Promise.all([
    readAmountStyle(currency),
    readDesignationChoices(
      (engagement.rates ?? []).flatMap(({ designationId, designationName }) =>
        designationId ? [{ id: designationId, name: designationName ?? undefined }] : [],
      ),
    ),
  ]);

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{engagementsTitle}</p>
        <h1 id={headingId} className="text-title wrap-anywhere">
          Edit {name}
        </h1>
      </header>

      <EditEngagementForm
        labelledBy={headingId}
        engagementName={name}
        choices={{
          currency,
          style,
          designations,
          responsible: responsibleId
            ? { value: responsibleId, label: responsibleName ?? nobodyResponsible }
            : undefined,
        }}
        defaultValues={changeEngagementValues(clientId, { ...engagement, id: engagement.id ?? engagementId })}
      />
    </div>
  );
}
