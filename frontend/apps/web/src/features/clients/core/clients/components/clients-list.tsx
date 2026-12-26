"use client";

import type { DataTableColumn, DataTablePage } from "@dewiride/erp-ui/components/data-table/data-table";
import { DataTableOptionsFilter } from "@dewiride/erp-ui/components/data-table/filters/options-filter";
import { DataTableTextFilter } from "@dewiride/erp-ui/components/data-table/filters/text-filter";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import Link from "next/link";

import type { ListFilterValue, ListQuery } from "@/shared/lists/list-query";
import { ListTable } from "@/shared/lists/list-table";

import { clientsNavigation } from "../../nav";
import { clientKinds, clientSearchMaxLength, clientsList, clientStatuses } from "../lists/clients.list";

import { clientPath } from "./client-paths";
import type { ClientRow } from "./client-rows";
import { ClientStatusBadge } from "./client-status-badge";
import { kindLabel, notRecorded, paymentDaysText, statusLabel } from "./client-text";

const kindOptions = clientKinds.map((kind) => ({ value: kind, label: kindLabel(kind) }));

const statusOptions = clientStatuses.map((status) => ({ value: status, label: statusLabel(status) }));

const noChoices: readonly string[] = [];

const clientColumns: readonly DataTableColumn<ClientRow>[] = [
  {
    id: "legalName",
    header: "Name",
    cell: (client) => (
      <>
        <Link
          href={clientPath(client.id)}
          prefetch={false}
          className="rounded-sm font-medium break-words whitespace-normal text-primary underline-offset-4 focus-ring hover:underline"
          data-testid="client-name"
        >
          {client.legalName}
        </Link>
        {client.tradeName === undefined ? null : (
          <span className="block text-sm font-normal break-words whitespace-normal text-muted-foreground">
            {client.tradeName}
          </span>
        )}
      </>
    ),
    sort: "text",
    hideable: false,
    role: "title",
    className: "max-w-80",
  },
  {
    id: "kind",
    header: "Kind",
    cell: (client) => (client.kind === undefined ? notRecorded : kindLabel(client.kind)),
  },
  {
    id: "gstin",
    header: "GST number",
    cell: (client) =>
      client.gstin === undefined ? notRecorded : <span className="font-mono">{client.gstin}</span>,
    sort: "text",
  },
  {
    id: "place",
    header: "State or country",
    cell: (client) => client.place ?? notRecorded,
  },
  {
    id: "paymentDays",
    header: "Payment due",
    cell: (client) => (client.paymentDays === undefined ? notRecorded : paymentDaysText(client.paymentDays)),
    sort: "number",
  },
  {
    id: "status",
    header: "Status",
    cell: (client) =>
      client.status === undefined ? notRecorded : <ClientStatusBadge status={client.status} />,
    sort: "text",
  },
];

export function ClientsList({
  query,
  page,
  clients,
  labelledBy,
}: {
  query: ListQuery;
  page: DataTablePage;
  clients: readonly ClientRow[];
  labelledBy: string;
}) {
  const { search, kind, status } = query.filters;

  return (
    <ListTable
      basePath={clientsNavigation.basePath}
      definition={clientsList}
      query={query}
      page={page}
      label="Clients"
      labelledBy={labelledBy}
      noun={{ one: "client", other: "clients" }}
      columns={clientColumns}
      rows={clients}
      getRowId={(client) => client.id}
      noMatches="No clients match these filters."
      empty={
        <Empty className="border" data-testid="clients-empty">
          <EmptyHeader>
            <EmptyTitle>No clients yet.</EmptyTitle>
            <EmptyDescription>Clients appear here once they are added.</EmptyDescription>
          </EmptyHeader>
        </Empty>
      }
      filters={
        <>
          <DataTableTextFilter
            name="search"
            label="Name or GST number"
            defaultValue={typeof search === "string" ? search : ""}
            placeholder="Search by name or GST number"
            maxLength={clientSearchMaxLength}
          />
          <DataTableOptionsFilter
            name="kind"
            label="Kind"
            options={kindOptions}
            defaultValues={choices(kind)}
          />
          <DataTableOptionsFilter
            name="status"
            label="Status"
            options={statusOptions}
            defaultValues={choices(status)}
          />
        </>
      }
    />
  );
}

function choices(value: ListFilterValue | undefined): readonly string[] {
  return Array.isArray(value) ? value : noChoices;
}
