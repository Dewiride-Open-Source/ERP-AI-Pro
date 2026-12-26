import type { EngagementSummaryResponse } from "@dewiride/erp-api-client";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { BriefcaseBusinessIcon, PlusIcon } from "lucide-react";
import Link from "next/link";
import { unstable_rethrow } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";
import { SearchedList } from "@/shared/lists/searched/searched-list";
import type { SearchedListAddress, SearchedListView } from "@/shared/lists/searched/searched-list-view";

import { notRecorded } from "../../clients/components/client-text";
import { listEngagements } from "../server/queries";

import { engagementPath, newEngagementPath } from "./engagement-paths";
import {
  engagementColumns,
  engagementRows,
  engagementSearchKeys,
  engagementsPerPage,
  engagementsSearch,
  type EngagementRow,
} from "./engagement-rows";
import { EngagementStateBadge } from "./engagement-state-badge";
import { engagementsTitle } from "./engagement-text";

const engagementsHeadingId = "client-engagements-heading";

type EngagementsRead =
  | { readonly status: "read"; readonly engagements: readonly EngagementSummaryResponse[] }
  | { readonly status: "failed"; readonly reason: unknown };

export async function ClientEngagements({
  clientId,
  address,
  view,
  canChange,
}: {
  clientId: string;
  address: SearchedListAddress;
  view: SearchedListView;
  canChange: boolean;
}) {
  const read = await readEngagements(clientId);

  return (
    <Card data-testid="client-engagements">
      <CardHeader>
        <CardTitle>
          <h2 id={engagementsHeadingId} className="flex items-center gap-2">
            <BriefcaseBusinessIcon className="size-4 text-muted-foreground" aria-hidden />
            {engagementsTitle}
          </h2>
        </CardTitle>
        <CardDescription>
          What is agreed with this client, from when until when, and how it is paid. Running contracts come
          first.
        </CardDescription>
      </CardHeader>
      <CardContent className="grid min-w-0 gap-4">
        {canChange ? (
          <Button asChild size="sm" className="w-fit">
            <Link href={newEngagementPath(clientId)} data-testid="engagements-add">
              <PlusIcon data-icon="inline-start" aria-hidden />
              Add a contract
            </Link>
          </Button>
        ) : null}
        {read.status === "read" ? (
          <Engagements
            clientId={clientId}
            rows={engagementRows(read.engagements)}
            address={address}
            view={view}
            canChange={canChange}
          />
        ) : (
          <Unavailable reason={describeFailure(read.reason)} />
        )}
      </CardContent>
    </Card>
  );
}

// A client nothing is agreed with yet has nothing to search, so its empty list stands without the search.
function Engagements({
  clientId,
  rows,
  address,
  view,
  canChange,
}: {
  clientId: string;
  rows: readonly EngagementRow[];
  address: SearchedListAddress;
  view: SearchedListView;
  canChange: boolean;
}) {
  if (rows.length === 0) {
    return (
      <Empty className="border" data-testid="engagements-empty">
        <EmptyHeader>
          <EmptyTitle>No contracts are recorded yet.</EmptyTitle>
          {canChange ? <EmptyDescription>Add the first one with Add a contract.</EmptyDescription> : null}
        </EmptyHeader>
      </Empty>
    );
  }

  return (
    <SearchedList
      items={rows}
      pageSize={engagementsPerPage}
      keysOf={engagementSearchKeys}
      rowOf={(row) => ({ id: row.id, cells: engagementCells(clientId, row) })}
      address={address}
      view={view}
      label={engagementsTitle}
      labelledBy={engagementsHeadingId}
      noun={{ one: "contract", other: "contracts" }}
      search={engagementsSearch}
      columns={engagementColumns}
    />
  );
}

function engagementCells(clientId: string, row: EngagementRow) {
  return {
    name: (
      <Link
        href={engagementPath(clientId, row.id)}
        prefetch={false}
        className="rounded-sm wrap-anywhere text-primary underline-offset-4 focus-ring hover:underline"
      >
        {row.name}
      </Link>
    ),
    state: row.state === undefined ? notRecorded : <EngagementStateBadge state={row.state} />,
    billing: row.billing,
    amount: row.amount,
    dates: row.dates,
    responsible: <span className="wrap-anywhere">{row.responsible}</span>,
  };
}

async function readEngagements(clientId: string): Promise<EngagementsRead> {
  try {
    return { status: "read", engagements: await listEngagements(clientId) };
  } catch (error) {
    unstable_rethrow(error);
    return { status: "failed", reason: error };
  }
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}

function Unavailable({ reason }: { reason: string }) {
  return (
    <div
      role="status"
      data-testid="client-engagements-unavailable"
      className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
    >
      <p className="font-medium">The contracts are not available.</p>
      <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
    </div>
  );
}
