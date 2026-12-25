import { Card, CardContent, CardHeader, CardTitle } from "@dewiride/erp-ui/components/ui/card";
import { redirect } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";
import { requireSession } from "@/shared/auth/session";
import { listApiParameters } from "@/shared/lists/list-api";
import { listHref, readListQuery, withPage, type SearchParameters } from "@/shared/lists/list-query";

import { notesNavigation } from "../../nav";
import { notesList } from "../lists/notes.list";
import { readNotes } from "../server/queries";

import { NotesList } from "./notes-list";

const listHeadingId = "notes-list-heading";

export async function NotesOverview({ searchParameters }: { searchParameters: SearchParameters }) {
  const { basePath, title, area } = notesNavigation;
  const { query, canonical } = readListQuery(searchParameters, notesList);
  if (!canonical) redirect(listHref(basePath, query, notesList));

  await requireSession();
  const read = await readNotes(listApiParameters(query, notesList));
  const totalPages = read.status === "read" ? (read.list.totalPages ?? 0) : query.page;
  if (query.page > Math.max(1, totalPages)) {
    redirect(listHref(basePath, withPage(query, Math.max(1, totalPages)), notesList));
  }

  return (
    <div className="grid gap-section">
      <header>
        <p className="text-eyebrow text-primary uppercase">{area.title}</p>
        <h1 className="text-title">{title}</h1>
      </header>

      <Card className="max-w-4xl" data-testid="notes-list-card">
        <CardHeader>
          <CardTitle>
            <h2 id={listHeadingId}>All notes</h2>
          </CardTitle>
        </CardHeader>
        <CardContent>
          {read.status === "read" ? (
            <NotesList
              query={query}
              page={{
                page: read.list.page ?? query.page,
                pageSize: read.list.pageSize ?? query.pageSize,
                totalCount: read.list.totalCount ?? 0,
                pageCount: totalPages,
              }}
              rows={(read.list.items ?? []).flatMap(({ id, name }) => (id && name ? [{ id, name }] : []))}
              labelledBy={listHeadingId}
            />
          ) : (
            <p role="status">
              Notes are not available.{" "}
              {read.reason instanceof ApiError ? read.reason.message : "The API did not respond."}
            </p>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
