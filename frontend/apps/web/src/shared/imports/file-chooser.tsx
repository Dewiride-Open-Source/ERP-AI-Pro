"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { FileDropZone } from "@dewiride/erp-ui/components/upload/file-drop-zone";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { DownloadIcon, FileSpreadsheetIcon } from "lucide-react";
import type { ReactNode } from "react";

import { saveFile } from "../api/download/download";

import type { ImportedFile } from "./csv-file";
import { csvFileTypes } from "./file-text";
import type { ChosenFile, FileChoice } from "./use-chosen-file";

export interface TemplateFile {
  readonly label: string;
  readonly name: string;
  readonly text: string;
}

export interface ColumnHelp {
  readonly column: string;
  readonly text: string;
}

export interface FileChooserProps<T> {
  readonly testId: string;
  readonly layout: string;
  readonly template: TemplateFile;
  readonly imported: ImportedFile;
  readonly choice: FileChoice<T>;
  readonly summary: (name: string, content: T) => string;
  readonly children?: ReactNode;
}

export function FileChooser<T>({
  testId,
  layout,
  template,
  imported,
  choice: { chosen, locked, take, refuse },
  summary,
  children,
}: FileChooserProps<T>) {
  return (
    <Card data-testid={`${testId}-file-chooser`}>
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <FileSpreadsheetIcon className="size-4 text-muted-foreground" aria-hidden />
            Choose the file
          </h2>
        </CardTitle>
        <CardDescription>{layout}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {children}
        <TemplateDownload testId={testId} template={template} />
        <FileDropZone
          accept={csvFileTypes}
          maxSizeBytes={imported.maxBytes}
          label="Drop a CSV file here"
          hint="Or choose one. In Excel, save the sheet as CSV UTF-8 (Comma delimited)."
          disabled={locked}
          onFileAccepted={take}
          onFileRejected={refuse}
        />
        <p role="status" className="text-sm wrap-anywhere" data-testid={`${testId}-file-status`}>
          {statusText(chosen, summary)}
        </p>
        {chosen.status === "refused" ? (
          <p
            key={chosen.attempt}
            role="alert"
            className="text-sm wrap-anywhere text-destructive"
            data-testid={`${testId}-file-refusal`}
          >
            {chosen.message}
          </p>
        ) : null}
      </CardContent>
    </Card>
  );
}

export function ColumnHelpList({ columns }: { columns: readonly ColumnHelp[] }) {
  return (
    <dl className="grid gap-2 text-sm sm:grid-cols-[auto_minmax(0,1fr)] sm:gap-x-4">
      {columns.map(({ column, text }) => (
        <div key={column} className="contents">
          <dt className="font-medium">{column}</dt>
          <dd className="text-muted-foreground">{text}</dd>
        </div>
      ))}
    </dl>
  );
}

function TemplateDownload({
  testId,
  template: { label, name, text },
}: {
  testId: string;
  template: TemplateFile;
}) {
  const hydrated = useHydrated();

  return (
    <Button
      type="button"
      variant="outline"
      className="justify-self-start"
      disabled={!hydrated}
      data-hydrating={hydrated ? undefined : ""}
      onClick={() => saveFile(new Blob([text], { type: "text/csv;charset=utf-8" }), name)}
      data-testid={`${testId}-template`}
    >
      <DownloadIcon data-icon="inline-start" aria-hidden />
      {label}
    </Button>
  );
}

function statusText<T>(chosen: ChosenFile<T>, summary: (name: string, content: T) => string): string {
  switch (chosen.status) {
    case "reading":
      return `Reading ${chosen.name}…`;
    case "read":
      return summary(chosen.name, chosen.content);
    case "none":
    case "refused":
      return "";
  }
}
