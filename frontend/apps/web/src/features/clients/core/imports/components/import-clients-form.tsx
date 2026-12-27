"use client";

import { Card, CardContent, CardHeader, CardTitle } from "@dewiride/erp-ui/components/ui/card";
import { TableCell, TableRow } from "@dewiride/erp-ui/components/ui/table";
import { Columns3Icon } from "lucide-react";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import { useCallback, useMemo, useState } from "react";

import { useReferenceCodes, type ReferenceCodes } from "@/features/platform/reference-data";
import { rejectedActionState } from "@/shared/forms/client/rejected-action";
import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { FileCheck, FileProblems, FileRows, type FileRowsColumn } from "@/shared/imports/file-check";
import { ColumnHelpList, FileChooser, type TemplateFile } from "@/shared/imports/file-chooser";
import { ImportForm } from "@/shared/imports/import-form";
import { withFileLines } from "@/shared/imports/import-text";
import { useChosenFile, type FileReading } from "@/shared/imports/use-chosen-file";

import { kindLabel, notRecorded, paymentDaysText } from "../../clients/components/client-text";
import { clientsNavigation } from "../../nav";
import { importClientsSchema, type ImportClientsValues } from "../forms/client-import.schema";
import { checkClientImport, importClients, type ClientImportCheckAnswer } from "../server/actions";

import { checkedClientsFile, type CheckedClientsFile, type KnownClient } from "./checked-clients-file";
import { clientsFile, columnName, readClientsFile, type ClientsFileRow } from "./clients-file";
import {
  addClientsText,
  addedClientsText,
  clientsFileColumnHelp,
  clientsFileLayout,
  clientsFileSummary,
  nothingAdded,
  uncheckedFileText,
  withoutGstNumberText,
} from "./clients-file-text";
import { clientsSample, clientsSampleName } from "./clients-sample";

type Outcome = { readonly added: number; readonly known: number };

const testId = "client";

const sample: TemplateFile = {
  label: "Download a sample file",
  name: clientsSampleName,
  text: clientsSample,
};

const addedColumns: readonly FileRowsColumn[] = [
  { name: "Line", numeric: true },
  { name: "Name" },
  { name: "Kind" },
  { name: "GST number" },
  { name: "State or country" },
  { name: "Payment due" },
];

const knownColumns: readonly FileRowsColumn[] = [
  { name: "Line", numeric: true },
  { name: "GST number" },
  { name: "Name in the ERP" },
];

export function ImportClientsForm() {
  const codes = useReferenceCodes();

  return (
    <>
      {codes === undefined ? <ListsUnavailable /> : <ClientsFileForm codes={codes} />}
      <Card data-testid="client-file-columns">
        <CardHeader>
          <CardTitle>
            <h2 className="flex items-center gap-2">
              <Columns3Icon className="size-4 text-muted-foreground" aria-hidden />
              Columns of the file
            </h2>
          </CardTitle>
        </CardHeader>
        <CardContent>
          <ColumnHelpList columns={clientsFileColumnHelp} />
        </CardContent>
      </Card>
    </>
  );
}

function ClientsFileForm({ codes }: { codes: ReferenceCodes }) {
  const choice = useChosenFile<CheckedClientsFile>(clientsFile, (text, name) => checkFile(text, name, codes));
  const { chosen } = choice;

  return (
    <>
      <FileChooser
        testId={testId}
        layout={clientsFileLayout}
        template={sample}
        imported={clientsFile}
        choice={choice}
        summary={clientsFileSummary}
      />
      {chosen.status === "read" ? (
        <FileCheck key={chosen.attempt} testId={testId} name={chosen.name}>
          <CheckedClients file={chosen.content} onSending={choice.lock} />
        </FileCheck>
      ) : null}
    </>
  );
}

function CheckedClients({
  file: { rows, added, known, problems },
  onSending,
}: {
  file: CheckedClientsFile;
  onSending: (sending: boolean) => void;
}) {
  return (
    <>
      {problems.length > 0 ? <FileProblems testId={testId} problems={problems} /> : null}
      {added.length > 0 ? <AddedClients rows={added} /> : null}
      {known.length > 0 ? <KnownClients clients={known} /> : null}
      {problems.length === 0 && added.length > 0 ? (
        <SendClients rows={rows} added={added} onSending={onSending} />
      ) : null}
    </>
  );
}

function AddedClients({ rows }: { rows: readonly ClientsFileRow[] }) {
  return (
    <FileRows testId="client-file-added" title="New clients" columns={addedColumns}>
      {rows.map(({ line, client, place }) => (
        <TableRow key={line}>
          <TableCell className="text-right tabular-nums">{line}</TableCell>
          <TableCell className="max-w-64 min-w-40 wrap-anywhere whitespace-normal">
            {client.legalName}
          </TableCell>
          <TableCell>{kindLabel(client.kind)}</TableCell>
          <TableCell className="font-mono">{client.gstin === "" ? notRecorded : client.gstin}</TableCell>
          <TableCell className="max-w-56 wrap-anywhere whitespace-normal">{place ?? notRecorded}</TableCell>
          <TableCell className="tabular-nums">{paymentDaysText(Number(client.paymentDays))}</TableCell>
        </TableRow>
      ))}
    </FileRows>
  );
}

function KnownClients({ clients }: { clients: readonly KnownClient[] }) {
  return (
    <FileRows testId="client-file-known" title="There already" columns={knownColumns}>
      {clients.map(({ line, gstin, legalName }) => (
        <TableRow key={line}>
          <TableCell className="text-right tabular-nums">{line}</TableCell>
          <TableCell className="font-mono">{gstin}</TableCell>
          <TableCell className="min-w-40 wrap-anywhere whitespace-normal">{legalName}</TableCell>
        </TableRow>
      ))}
    </FileRows>
  );
}

// Every row of the file is sent, the clients that are there already too, so the ERP decides in the moment it saves which of
// them are new.
function SendClients({
  rows,
  added,
  onSending,
}: {
  rows: readonly ClientsFileRow[];
  added: readonly ClientsFileRow[];
  onSending: (sending: boolean) => void;
}) {
  const [outcome, setOutcome] = useState<Outcome>();
  const lines = useMemo(() => rows.map((row) => row.line), [rows]);
  const defaultValues = useMemo(() => ({ clients: rows.map((row) => row.client) }), [rows]);
  const action = useCallback<FormAction<ImportClientsValues>>(
    async (previous, submission) => {
      const answer = await importClients(previous, submission);
      if (answer.status === "succeeded") setOutcome({ added: answer.added, known: answer.known });
      return withFileLines(answer, { member: "clients", lines, nothingSaved: nothingAdded, columnName });
    },
    [lines],
  );
  const sending = useActionForm({ schema: importClientsSchema, action, defaultValues, idempotent: true });

  return (
    <ImportForm
      testId={testId}
      sending={sending}
      onSending={onSending}
      note={withoutGstNumberText(added.filter(({ client }) => client.gstin === "").length)}
      button={addClientsText(added.length)}
      outcome={
        outcome === undefined
          ? undefined
          : {
              text: addedClientsText(outcome.added, outcome.known),
              href: clientsNavigation.basePath,
              link: "Open the clients",
            }
      }
    />
  );
}

function ListsUnavailable() {
  return (
    <div
      role="status"
      data-testid="client-import-unavailable"
      className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
    >
      <p className="font-medium">A file cannot be checked right now.</p>
      <p className="mt-1 text-sm text-muted-foreground">
        The lists of States, countries and currencies are not available. Try again later.
      </p>
    </div>
  );
}

// The rows that are right by themselves are asked about even while others are wrong, so the page tells every mistake of the
// file at once.
async function checkFile(
  text: string,
  name: string,
  codes: ReferenceCodes,
): Promise<FileReading<CheckedClientsFile>> {
  const file = readClientsFile(text, codes);
  if (file.rows.length === 0) return { content: checkedClientsFile(file, { known: [], problems: [] }) };

  let answer: ClientImportCheckAnswer;
  try {
    answer = await checkClientImport(file.rows.map((row) => row.client));
  } catch (error) {
    unstable_rethrow(error);
    const { message, reference } = rejectedActionState(error, unstable_isUnrecognizedActionError);
    answer = { status: "refused", message, reference };
  }
  return answer.status === "checked"
    ? { content: checkedClientsFile(file, answer) }
    : { refusal: uncheckedFileText(name, answer.message, answer.reference) };
}
