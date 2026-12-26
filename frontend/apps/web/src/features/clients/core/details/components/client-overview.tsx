import type { Route } from "next";
import { notFound, redirect } from "next/navigation";
import { Suspense } from "react";

import { gstRegistrationNavigation } from "@/features/finance/core";
import { auditNavigation, RecordHistory, RecordHistorySkeleton } from "@/features/platform/audit";
import { ApiError } from "@/shared/api/problem-details";
import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";
import { isFeatureEnabled } from "@/shared/feature-flags/feature-flags";
import { getFeatureFlags } from "@/shared/feature-flags/queries";
import type { SearchParameters } from "@/shared/lists/list-query";
import {
  readSearchedListView,
  searchedListHref,
  type SearchedListAddress,
} from "@/shared/lists/searched/searched-list-view";

import { clientPath } from "../../clients/components/client-paths";
import { ClientStatusBadge } from "../../clients/components/client-status-badge";
import { kindLabel } from "../../clients/components/client-text";
import { ClientContacts } from "../../contacts/components/client-contacts";
import { ClientContactsSkeleton } from "../../contacts/components/client-contacts-skeleton";
import { ClientEngagements } from "../../engagements/components/client-engagements";
import { ClientEngagementsSkeleton } from "../../engagements/components/client-engagements-skeleton";
import { clientsNavigation } from "../../nav";
import { ClientTaxes } from "../../taxes/components/client-taxes";
import { ClientTaxesSkeleton } from "../../taxes/components/client-taxes-skeleton";
import { getClient } from "../server/queries";

import { ClientActions } from "./client-actions";
import { ClientDetails } from "./client-details";
import { clientTitle } from "./client-page-title";

// The address of the page also holds the search and the page of the contracts with the client.
export async function ClientOverview({
  clientId,
  searchParameters,
}: {
  clientId: string;
  searchParameters: SearchParameters;
}) {
  const read = await getClient(clientId);
  if (read.status === "missing") notFound();
  if (read.status === "failed") return <ClientUnavailable reason={describeFailure(read.reason)} />;

  const { client } = read;
  const id = client.id ?? clientId;
  const address: SearchedListAddress = { path: clientPath(id) as Route };
  const { view, canonical } = readSearchedListView(searchParameters);
  if (!canonical) redirect(searchedListHref(address, view));

  const name = client.legalName || clientTitle;
  const [session, flags] = await Promise.all([requireSession(), getFeatureFlags()]);
  const canChange = mayShow(session, "clients.core.clients.change");
  const mayOpen = ({
    permission,
    featureFlag,
  }: typeof auditNavigation | typeof gstRegistrationNavigation): boolean =>
    mayShow(session, permission) && isFeatureEnabled(flags, featureFlag);

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-4">
        <div className="grid gap-1">
          <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
          <h1 className="text-title wrap-anywhere">{name}</h1>
          <p className="flex flex-wrap items-center gap-2 text-muted-foreground">
            {client.kind ? <span>{kindLabel(client.kind)}</span> : null}
            {client.status ? (
              <>
                {" "}
                <ClientStatusBadge status={client.status} testId="client-status" />
              </>
            ) : null}
          </p>
        </div>
        {canChange ? (
          <ClientActions
            client={{
              id,
              name,
              status: client.status ?? undefined,
              version: client.version ?? undefined,
            }}
          />
        ) : null}
      </header>

      <ClientDetails client={client} />

      <Suspense fallback={<ClientTaxesSkeleton />}>
        <ClientTaxes
          client={{ ...client, id }}
          canChange={canChange}
          showsRegistration={mayOpen(gstRegistrationNavigation)}
        />
      </Suspense>

      <Suspense fallback={<ClientContactsSkeleton />}>
        <ClientContacts clientId={id} canChange={canChange} />
      </Suspense>

      <Suspense fallback={<ClientEngagementsSkeleton />}>
        <ClientEngagements clientId={id} address={address} view={view} canChange={canChange} />
      </Suspense>

      {mayOpen(auditNavigation) ? (
        <Suspense fallback={<RecordHistorySkeleton />}>
          <RecordHistory recordId={id} recordName={name} />
        </Suspense>
      ) : null}
    </div>
  );
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}

function ClientUnavailable({ reason }: { reason: string }) {
  return (
    <div className="grid gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
        <h1 className="text-title">{clientTitle}</h1>
      </header>
      <div
        role="status"
        data-testid="client-unavailable"
        className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
      >
        <p className="font-medium">This client&apos;s details are not available.</p>
        <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
      </div>
    </div>
  );
}
