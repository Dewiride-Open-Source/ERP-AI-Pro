import { compareIsoDates } from "@dewiride/erp-ui/lib/calendar-date";

import { countedRows } from "@/shared/imports/csv-file";
import type { ColumnHelp } from "@/shared/imports/file-chooser";
import { problemsText } from "@/shared/imports/import-text";
import { maxOptionValues } from "@/shared/lists/list-definition";
import { listHref, type ListQuery } from "@/shared/lists/list-query";

import {
  maxImportedRates,
  rateScale,
  sourceMaxLength,
} from "../../exchange-rates/forms/exchange-rate.schema.ts";
import { exchangeRatesList } from "../../exchange-rates/lists/exchange-rates.list.ts";

import { ratesFile, unitChoices, type RatesFile, type RatesFileRow } from "./rates-file.ts";

export const nothingRecorded =
  "No rate of the file was recorded. Correct these lines in the file, then choose it again.";

export const ratesFileLayout = `The first line names the columns, in any order and any case, and each line after it is one rate. A file holds at most ${countedRows(maxImportedRates, ratesFile.noun)}.`;

export const ratesFileColumnHelp: readonly ColumnHelp[] = [
  {
    column: "date",
    text: "The day of the rate, written as 31-03-2026 or 2026-03-31: today or an earlier day.",
  },
  { column: "currency", text: "The code of a foreign currency, such as USD." },
  { column: "unit", text: `How many units of the currency the rate is for: ${unitChoices}.` },
  {
    column: "rate",
    text: `The rupees for those units, with up to ${rateScale} digits after the decimal point.`,
  },
  { column: "source", text: `Optional. Where the rate comes from, up to ${sourceMaxLength} characters.` },
];

export function importButtonText(rates: number): string {
  return `Import ${countedRows(rates, ratesFile.noun)}`;
}

export function fileSummaryText(name: string, { rows, problems }: RatesFile): string {
  return problems.length > 0
    ? problemsText(name, problems.length)
    : `${name} holds ${countedRows(rows.length, ratesFile.noun)}.`;
}

export function importOutcomeText(recorded: number, unchanged: number): string {
  const first =
    recorded === 0 ? "Recorded no new rates." : `Recorded ${countedRows(recorded, ratesFile.noun)}.`;
  if (unchanged === 0) return first;
  const kept =
    unchanged === 1
      ? "1 rate was already recorded and was left as it was."
      : `${countedRows(unchanged, ratesFile.noun)} were already recorded and were left as they were.`;
  return `${first} ${kept}`;
}

// The rates a file recorded are found again by their currencies and their first and last day; the codes are sorted as the
// list orders a chosen filter's values, so the address is already the list's own.
export function importedRatesHref<TBasePath extends string>(
  basePath: TBasePath,
  rows: readonly RatesFileRow[],
) {
  const currencies = [...new Set(rows.map((row) => row.currency))].sort();
  const days = rows.map((row) => row.rateDate).sort(compareIsoDates);
  const query: ListQuery = {
    page: 1,
    pageSize: exchangeRatesList.defaultPageSize,
    sort: exchangeRatesList.defaultSort,
    filters: {
      ...(currencies.length > 0 && currencies.length <= maxOptionValues ? { currency: currencies } : {}),
      ...(days.length > 0 ? { day: { from: days[0] ?? "", to: days.at(-1) ?? "" } } : {}),
    },
    hiddenColumns: [],
  };
  return listHref(basePath, query, exchangeRatesList);
}
