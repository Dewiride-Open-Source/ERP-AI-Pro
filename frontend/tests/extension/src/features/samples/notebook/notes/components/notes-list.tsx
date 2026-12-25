"use client";

import type { DataTableColumn, DataTablePage } from "@dewiride/erp-ui/components/data-table/data-table";
import { DataTableTextFilter } from "@dewiride/erp-ui/components/data-table/filters/text-filter";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";

import type { ListQuery } from "@/shared/lists/list-query";
import { ListTable } from "@/shared/lists/list-table";

import { notesNavigation } from "../../nav";
import { noteNameMaxLength, notesList } from "../lists/notes.list";

export interface NoteRow {
  readonly id: string;
  readonly name: string;
}

const noteColumns: readonly DataTableColumn<NoteRow>[] = [
  { id: "name", header: "Name", cell: (row) => row.name, sort: "text", hideable: false, role: "title" },
];

export function NotesList({
  query,
  page,
  rows,
  labelledBy,
}: {
  query: ListQuery;
  page: DataTablePage;
  rows: readonly NoteRow[];
  labelledBy: string;
}) {
  const { name } = query.filters;

  return (
    <ListTable
      basePath={notesNavigation.basePath}
      definition={notesList}
      query={query}
      page={page}
      label="Notes"
      labelledBy={labelledBy}
      noun={{ one: "note", other: "notes" }}
      columns={noteColumns}
      rows={rows}
      getRowId={(row) => row.id}
      noMatches="No notes match these filters."
      empty={
        <Empty className="border" data-testid="notes-empty">
          <EmptyHeader>
            <EmptyTitle>No notes yet.</EmptyTitle>
            <EmptyDescription>Notes appear here once they are written.</EmptyDescription>
          </EmptyHeader>
        </Empty>
      }
      filters={
        <DataTableTextFilter
          name="name"
          label="Name"
          defaultValue={typeof name === "string" ? name : ""}
          placeholder="Search by name"
          maxLength={noteNameMaxLength}
        />
      }
    />
  );
}
