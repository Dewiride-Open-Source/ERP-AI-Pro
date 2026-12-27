"use client";

import { TableCell, TableRow } from "@dewiride/erp-ui/components/ui/table";
import { formatDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";
import { useCallback, useMemo, useState } from "react";

import { useActionForm, type FormAction } from "@/shared/forms/client/use-action-form";
import { FileCheck, FileProblems, FileRows, type FileRowsColumn } from "@/shared/imports/file-check";
import { ColumnHelpList, FileChooser, type TemplateFile } from "@/shared/imports/file-chooser";
import { ImportForm } from "@/shared/imports/import-form";
import { withFileLines } from "@/shared/imports/import-text";
import { useChosenFile } from "@/shared/imports/use-chosen-file";

import { rateText, sourceText, unitText } from "../../exchange-rates/components/exchange-rate-display";
import {
  importExchangeRatesSchema,
  type ImportExchangeRatesValues,
} from "../../exchange-rates/forms/exchange-rate.schema";
import { importExchangeRates } from "../../exchange-rates/server/actions";
import { exchangeRatesNavigation } from "../../nav";
import type { CurrencyItem, ListRead } from "../../reference-lists/components/reference-options";
import { useReferenceList } from "../../reference-lists/hooks/use-reference-list";

import {
  fileSummaryText,
  importButtonText,
  importedRatesHref,
  importOutcomeText,
  nothingRecorded,
  ratesFileColumnHelp,
  ratesFileLayout,
} from "./import-outcome";
import {
  ratesFile,
  ratesTemplate,
  ratesTemplateName,
  readRatesFile,
  type RatesFile,
  type RatesFileRow,
} from "./rates-file";

type Outcome = { readonly recorded: number; readonly unchanged: number };

const testId = "exchange-rate";

const template: TemplateFile = {
  label: "Download the template",
  name: ratesTemplateName,
  text: ratesTemplate,
};

const shownColumns: readonly FileRowsColumn[] = [
  { name: "Line", numeric: true },
  { name: "Day" },
  { name: "Currency" },
  { name: "Rate", numeric: true },
  { name: "Per", numeric: true },
  { name: "Source" },
];

export function ImportExchangeRatesForm({ today }: { today: string }) {
  const currencies = useReferenceList("currencies");
  const known = useMemo(() => currencyCodes(currencies), [currencies]);
  const choice = useChosenFile<RatesFile>(ratesFile, (text) => ({
    content: readRatesFile(text, { today, currencies: known }),
  }));
  const { chosen } = choice;

  return (
    <>
      <FileChooser
        testId={testId}
        layout={ratesFileLayout}
        template={template}
        imported={ratesFile}
        choice={choice}
        summary={fileSummaryText}
      >
        <ColumnHelpList columns={ratesFileColumnHelp} />
      </FileChooser>

      {chosen.status === "read" ? (
        <FileCheck key={chosen.attempt} testId={testId} name={chosen.name}>
          <CheckedRates file={chosen.content} today={today} onSending={choice.lock} />
        </FileCheck>
      ) : null}
    </>
  );
}

function CheckedRates({
  file: { rows, problems },
  today,
  onSending,
}: {
  file: RatesFile;
  today: string;
  onSending: (sending: boolean) => void;
}) {
  return (
    <>
      {problems.length > 0 ? <FileProblems testId={testId} problems={problems} /> : null}
      {rows.length > 0 ? (
        <FileRows testId={`${testId}-file-rows`} title="Rates in the file" columns={shownColumns}>
          {rows.map((row) => (
            <TableRow key={row.line}>
              <TableCell className="text-right tabular-nums">{row.line}</TableCell>
              <TableCell>{formatDisplayDate(row.rateDate)}</TableCell>
              <TableCell>{row.currency}</TableCell>
              <TableCell className="text-right tabular-nums">{rateText(Number(row.rate))}</TableCell>
              <TableCell className="text-right tabular-nums">{unitText(Number(row.unit))}</TableCell>
              <TableCell className="max-w-64 wrap-anywhere whitespace-normal">
                {sourceText(row.source === "" ? null : row.source)}
              </TableCell>
            </TableRow>
          ))}
        </FileRows>
      ) : null}
      {problems.length === 0 ? <SendRates rows={rows} today={today} onSending={onSending} /> : null}
    </>
  );
}

// The file's rates are sent once all of them can be, keyed by the file chosen, so another file starts with a new form; the
// answer names each refused rate by its line.
function SendRates({
  rows,
  today,
  onSending,
}: {
  rows: readonly RatesFileRow[];
  today: string;
  onSending: (sending: boolean) => void;
}) {
  const [outcome, setOutcome] = useState<Outcome>();
  const schema = useMemo(() => importExchangeRatesSchema(today), [today]);
  const lines = useMemo(() => rows.map((row) => row.line), [rows]);
  const defaultValues = useMemo(
    () => ({
      rates: rows.map(({ currency, rateDate, rate, unit, source }) => ({
        currency,
        rateDate,
        rate,
        unit,
        source,
      })),
    }),
    [rows],
  );
  const action = useCallback<FormAction<ImportExchangeRatesValues>>(
    async (previous, submission) => {
      const answer = await importExchangeRates(previous, submission);
      if (answer.status === "succeeded")
        setOutcome({ recorded: answer.recorded, unchanged: answer.unchanged });
      return withFileLines(answer, { member: "rates", lines, nothingSaved: nothingRecorded });
    },
    [lines],
  );
  const sending = useActionForm({ schema, action, defaultValues, idempotent: true });

  return (
    <ImportForm
      testId={testId}
      sending={sending}
      onSending={onSending}
      button={importButtonText(rows.length)}
      outcome={
        outcome === undefined
          ? undefined
          : {
              text: importOutcomeText(outcome.recorded, outcome.unchanged),
              href: importedRatesHref(exchangeRatesNavigation.basePath, rows),
              link: "Open the rates of this file",
            }
      }
    />
  );
}

function currencyCodes(list: ListRead<CurrencyItem>): ReadonlySet<string> | undefined {
  return list.status === "read" ? new Set(list.items.map((item) => item.code)) : undefined;
}
