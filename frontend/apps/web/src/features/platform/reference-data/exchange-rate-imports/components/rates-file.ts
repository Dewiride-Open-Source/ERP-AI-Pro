import { compareIsoDates, formatDisplayDate, parseDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";
import { groupIndian, normaliseAmount } from "@dewiride/erp-ui/lib/indian-number";

import {
  readCsvFile,
  shownCell,
  type CellOf,
  type CsvFile,
  type CsvFileLayout,
  type RowReading,
} from "@/shared/imports/csv-file";
import { csvText } from "@/shared/imports/csv-records";

import {
  currencyCodePattern,
  exchangeRateUnits,
  indianRupee,
  maxImportedRates,
  maxRate,
  rateScale,
  sourceMaxLength,
} from "../../exchange-rates/forms/exchange-rate.schema.ts";

export type RatesFileColumn = "date" | "currency" | "unit" | "rate" | "source";

export interface RatesFileRow {
  readonly line: number;
  readonly currency: string;
  readonly rateDate: string;
  readonly rate: string;
  readonly unit: string;
  readonly source: string;
}

export type RatesFile = CsvFile<RatesFileRow>;

export interface RatesFileRules {
  readonly today: string;
  readonly currencies?: ReadonlySet<string> | undefined;
}

export const ratesFile: CsvFileLayout<RatesFileColumn> = {
  columns: { date: "date", currency: "currency", unit: "unit", rate: "rate", source: "source" },
  requiredColumns: ["date", "currency", "unit", "rate"],
  columnAdvice: "the columns are date, currency, unit, rate and source",
  noun: { one: "rate", other: "rates" },
  maxRows: maxImportedRates,
  maxBytes: 1_048_576,
};

export const ratesTemplateName = "exchange-rates-template.csv";

export const ratesTemplateExampleSource = "Example: replace this row with your own rates";

export const ratesTemplate = csvText([
  Object.values(ratesFile.columns),
  ["31-03-2026", "USD", "1", "85.0000", ratesTemplateExampleSource],
]);

type CellReading = { readonly value: string } | { readonly problem: string };

const unitTexts: ReadonlySet<string> = new Set(exchangeRateUnits.map(String));

export const unitChoices = `${exchangeRateUnits
  .slice(0, -1)
  .map((unit) => groupIndian(String(unit), 0))
  .join(", ")} or ${groupIndian(String(exchangeRateUnits.at(-1)), 0)}`;

const rateFigures = /^(-?)(\d*)(?:\.(\d*))?$/;

const amountDecoration = /[\s,₹]/g;

const leadingZeros = /^0+/;

export function readRatesFile(text: string, rules: RatesFileRules): RatesFile {
  const firstLines = new Map<string, number>();
  return readCsvFile(text, ratesFile, (cell, line) => {
    const reading = readRow(cell, line, rules);
    if ("problems" in reading) return reading;
    const { currency, rateDate } = reading.row;
    const key = `${currency} ${rateDate}`;
    const first = firstLines.get(key);
    if (first !== undefined) {
      const message = `${currency} for ${formatDisplayDate(rateDate)} is already on line ${first}.`;
      return { problems: [{ message }] };
    }
    firstLines.set(key, line);
    return reading;
  });
}

function readRow(
  cell: CellOf<RatesFileColumn>,
  line: number,
  { today, currencies }: RatesFileRules,
): RowReading<RatesFileRow> {
  const rateDate = readDate(cell("date"), today);
  const currency = readCurrency(cell("currency"), currencies);
  const unit = readUnit(cell("unit"));
  const rate = readRate(cell("rate"));
  const source = readSource(cell("source"));
  if ("value" in rateDate && "value" in currency && "value" in unit && "value" in rate && "value" in source) {
    return {
      row: {
        line,
        currency: currency.value,
        rateDate: rateDate.value,
        rate: rate.value,
        unit: unit.value,
        source: source.value,
      },
    };
  }
  const readings: readonly CellReading[] = [rateDate, currency, unit, rate, source];
  return {
    problems: readings.flatMap((reading) =>
      "problem" in reading ? [{ message: `${reading.problem}.` }] : [],
    ),
  };
}

function readDate(cell: string, today: string): CellReading {
  if (cell === "") return { problem: "the date is blank" };
  const isoDate = parseDisplayDate(cell);
  if (isoDate === null) {
    return { problem: `the date ${shownCell(cell)} is not a day written as 31-03-2026 or 2026-03-31` };
  }
  if (compareIsoDates(isoDate, today) > 0)
    return { problem: `the date ${formatDisplayDate(isoDate)} is after today` };
  return { value: isoDate };
}

function readCurrency(cell: string, known: ReadonlySet<string> | undefined): CellReading {
  if (cell === "") return { problem: "the currency is blank" };
  const code = cell.toUpperCase();
  if (!currencyCodePattern.test(code)) {
    return { problem: `the currency ${shownCell(cell)} is not a three-letter code such as USD` };
  }
  if (code === indianRupee) {
    return { problem: "the currency is INR, and rates are recorded for foreign currencies only" };
  }
  if (known !== undefined && !known.has(code))
    return { problem: `the currency ${code} is not one the ERP knows` };
  return { value: code };
}

function readUnit(cell: string): CellReading {
  if (cell === "") return { problem: "the unit is blank" };
  const unit = cell.replace(/[\s,]/g, "");
  return unitTexts.has(unit)
    ? { value: unit }
    : { problem: `the unit ${shownCell(cell)} is not ${unitChoices}` };
}

function readRate(cell: string): CellReading {
  if (cell === "") return { problem: "the rate is blank" };
  const figures = rateFigures.exec(cell.replace(amountDecoration, ""));
  const [, sign = "", integer = "", fraction = ""] = figures ?? [];
  if (figures === null || (integer === "" && fraction === "")) {
    return { problem: `the rate ${shownCell(cell)} is not a number such as 83.2475` };
  }
  if (fraction.length > rateScale) {
    return { problem: `the rate ${cell} has more than ${rateScale} digits after the decimal point` };
  }
  const notPositive = `the rate ${cell} is not more than 0`;
  const tooLarge = `the rate ${cell} is more than ${groupIndian(maxRate, 0)}`;
  if (sign !== "") return { problem: notPositive };
  if (integer.replace(leadingZeros, "").length > maxRate.length) return { problem: tooLarge };

  const normalised = normaliseAmount(`${integer}.${fraction}`, { scale: rateScale, allowNegative: false });
  const canonical = "canonical" in normalised ? normalised.canonical : "";
  const value = Number(canonical);
  if (canonical === "" || Number.isNaN(value)) {
    return { problem: `the rate ${shownCell(cell)} is not a number such as 83.2475` };
  }
  if (value === 0) return { problem: notPositive };
  if (value > Number(maxRate)) return { problem: tooLarge };
  return { value: canonical };
}

function readSource(cell: string): CellReading {
  if (cell === ratesTemplateExampleSource) {
    return { problem: "this is the template's example row; replace it with a rate of your own" };
  }
  if (cell.length > sourceMaxLength) {
    return { problem: `the source is longer than ${sourceMaxLength} characters` };
  }
  return { value: cell };
}
