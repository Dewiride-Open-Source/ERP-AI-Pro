import type { PagedResponseOfClientResponse } from "@dewiride/erp-api-client";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { FileUpIcon, PlusIcon } from "lucide-react";
import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";
import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";
import { listApiParameters, type ListApiParameters } from "@/shared/lists/list-api";
import { listHref, readListQuery, withPage, type SearchParameters } from "@/shared/lists/list-query";

import { clientsNavigation } from "../../nav";
import { clientsList } from "../lists/clients.list";
import { getClients } from "../server/queries";

import { clientRows } from "./client-rows";
import { ClientsList } from "./clients-list";

const listHeadingId = "clients-list-heading";

type ListRead =
  | { readonly status: "read"; readonly list: PagedResponseOfClientResponse }
  | { readonly status: "failed"; readonly reason: unknown };

export async function ClientsOverview({ searchParameters }: { searchParameters: SearchParameters }) {
  const { basePath, title, icon: Icon } = clientsNavigation;
  const { query, canonical } = readListQuery(searchParameters, clientsList);
  if (!canonical) redirect(listHref(basePath, query, clientsList));

  const session = await requireSession();
  const canCreate = mayShow(session, "clients.core.clients.create");
  const read = await readList(listApiParameters(query, clientsList));
  if (read.status === "read") {
    const totalPages = read.list.totalPages ?? 0;
    if (query.page > 1 && query.page > totalPages) {
      redirect(listHref(basePath, withPage(query, Math.max(1, totalPages)), clientsList));
    }
  }

  return (
    <div className="grid gap-section">
      <header className="flex flex-wrap items-end justify-between gap-4">
        <h1 className="text-title">{title}</h1>
        {canCreate ? (
          <div className="flex flex-wrap gap-2">
            <Button asChild variant="outline">
              <Link href="/clients/core/clients/import">
                <FileUpIcon aria-hidden />
                Add from a file
              </Link>
            </Button>
            <Button asChild>
              <Link href="/clients/core/clients/new">
                <PlusIcon aria-hidden />
                Add a client
              </Link>
            </Button>
          </div>
        ) : null}
      </header>

      <Card data-testid="clients-list-card">
        <CardHeader>
          <CardTitle>
            <h2 id={listHeadingId} className="flex items-center gap-2">
              <Icon className="size-4 text-muted-foreground" aria-hidden />
              All clients
            </h2>
          </CardTitle>
          <CardDescription>
            A company with GST numbers in two States is listed twice, once for each number.
          </CardDescription>
        </CardHeader>
        <CardContent>
          {read.status === "read" ? (
            <ClientsList
              query={query}
              page={{
                page: read.list.page ?? query.page,
                pageSize: read.list.pageSize ?? query.pageSize,
                totalCount: read.list.totalCount ?? 0,
                pageCount: read.list.totalPages ?? 0,
              }}
              clients={clientRows(read.list.items ?? [])}
              labelledBy={listHeadingId}
            />
          ) : (
            <Unavailable reason={describeFailure(read.reason)} />
          )}
        </CardContent>
      </Card>
    </div>
  );
}

async function readList(parameters: ListApiParameters): Promise<ListRead> {
  try {
    return { status: "read", list: await getClients(parameters) };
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
      data-testid="clients-unavailable"
      className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
    >
      <p className="font-medium">Clients are not available.</p>
      <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
    </div>
  );
}
