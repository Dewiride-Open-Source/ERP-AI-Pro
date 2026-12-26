import { notFound } from "next/navigation";
import Link from "next/link";
import { Suspense } from "react";

import { RecordFiles, RecordFilesSkeleton } from "@/features/platform/attachments";
import { auditNavigation, RecordHistory, RecordHistorySkeleton } from "@/features/platform/audit";
import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";
import { isFeatureEnabled } from "@/shared/feature-flags/feature-flags";
import { getFeatureFlags } from "@/shared/feature-flags/queries";

import { clientPath } from "../../clients/components/client-paths";
import { getClient } from "../../details/server/queries";
import { engagementFiles } from "../../engagements/components/engagement-paths";
import { EngagementStateBadge } from "../../engagements/components/engagement-state-badge";
import { engagementsTitle, engagementTitle } from "../../engagements/components/engagement-text";
import { EngagementUnavailable } from "../../engagements/components/engagement-unavailable";
import { getEngagement } from "../../engagements/server/queries";

import { EngagementActions } from "./engagement-actions";
import { EngagementDetails } from "./engagement-details";

export async function EngagementOverview({
  clientId,
  engagementId,
}: {
  clientId: string;
  engagementId: string;
}) {
  const [clientRead, read] = await Promise.all([getClient(clientId), getEngagement(clientId, engagementId)]);
  if (clientRead.status === "missing" || read.status === "missing") notFound();
  if (read.status === "failed") {
    return (
      <EngagementUnavailable
        title={engagementTitle}
        message="The details of this contract are not available."
        reason={read.reason}
      />
    );
  }

  const { engagement } = read;
  const id = engagement.id ?? engagementId;
  const name = engagement.name || engagementTitle;
  const client = clientRead.status === "read" ? clientRead.client.legalName || undefined : undefined;
  const [session, flags] = await Promise.all([requireSession(), getFeatureFlags()]);
  const canChange = mayShow(session, "clients.core.clients.change");
  const showsHistory =
    mayShow(session, auditNavigation.permission) && isFeatureEnabled(flags, auditNavigation.featureFlag);

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-4">
        <div className="grid gap-1">
          <p className="text-eyebrow text-primary uppercase">{engagementsTitle}</p>
          <h1 className="text-title wrap-anywhere">{name}</h1>
          <p className="flex flex-wrap items-center gap-2 text-muted-foreground">
            <span className="min-w-0 wrap-anywhere">
              For{" "}
              <Link
                href={clientPath(clientId)}
                className="rounded-sm text-primary underline-offset-4 focus-ring hover:underline"
                data-testid="engagement-client"
              >
                {client ?? "the client"}
              </Link>
            </span>
            {engagement.state ? (
              <>
                {" "}
                <EngagementStateBadge state={engagement.state} testId="engagement-state" />
              </>
            ) : null}
          </p>
        </div>
        {canChange ? (
          <EngagementActions
            clientId={clientId}
            engagementId={id}
            name={name}
            ended={engagement.state === "ended"}
          />
        ) : null}
      </header>

      <EngagementDetails engagement={engagement} canChange={canChange} />

      <Suspense fallback={<RecordFilesSkeleton />}>
        <RecordFiles
          record={engagementFiles(id)}
          title="Signed agreement"
          description="The files of what was agreed and signed with the client."
          canChange={canChange}
        />
      </Suspense>

      {showsHistory ? (
        <Suspense fallback={<RecordHistorySkeleton />}>
          <RecordHistory recordId={id} recordName={name} />
        </Suspense>
      ) : null}
    </div>
  );
}
