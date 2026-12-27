import { nameKey } from "@dewiride/erp-ui/lib/search/search-text";

import { readCsvRecords, type CsvRecord } from "./csv-records.ts";

export interface RowNoun {
  readonly one: string;
  readonly other: string;
}

export interface ImportedFile {
  readonly noun: RowNoun;
  readonly maxRows: number;
  readonly maxBytes: number;
}

export interface CsvFileLayout<TColumn extends string> extends ImportedFile {
  readonly columns: Readonly<Record<TColumn, string>>;
  readonly requiredColumns: readonly TColumn[];
  readonly columnAdvice: string;
}

export interface FileProblem {
  readonly line: number | undefined;
  readonly text: string;
}

export interface CsvFile<TRow> {
  readonly rows: readonly TRow[];
  readonly problems: readonly FileProblem[];
}

export interface RowProblem {
  readonly column?: string | undefined;
  readonly message: string;
}

export type RowReading<TRow> = { readonly row: TRow } | { readonly problems: readonly RowProblem[] };

export type CellOf<TColumn extends string> = (column: TColumn) => string;

const counts = new Intl.NumberFormat("en-IN");

const shownCellLength = 40;

// The first line of the file names its columns, in any order and however a person writes their names, and every other line is
// a row the caller reads from its cells; each problem is named by the line it is on, so all of them can be corrected at once.
export function readCsvFile<TColumn extends string, TRow>(
  text: string,
  layout: CsvFileLayout<TColumn>,
  readRow: (cell: CellOf<TColumn>, line: number) => RowReading<TRow>,
): CsvFile<TRow> {
  const [header, ...data] = readCsvRecords(text);
  if (header === undefined) return refused({ line: undefined, text: "The file is empty." });
  if (header.fault !== undefined) return refused(problemOfRow(header.line, { message: `${header.fault}.` }));

  const { columns, problems: headerProblems } = headerColumns(header, layout);
  if (headerProblems.length > 0) return { rows: [], problems: headerProblems };
  const { noun, maxRows } = layout;
  if (data.length === 0) {
    return refused({ line: undefined, text: `The file holds no ${noun.other} under its header line.` });
  }
  if (data.length > maxRows) {
    return refused({
      line: undefined,
      text: `The file holds ${countedRows(data.length, noun)}, and an import takes at most ${counts.format(maxRows)}. Split it into smaller files.`,
    });
  }

  const rows: TRow[] = [];
  const problems: FileProblem[] = [];
  for (const record of data) {
    if (record.fault !== undefined) {
      problems.push(problemOfRow(record.line, { message: `${record.fault}.` }));
      continue;
    }
    const { cells, unnamed } = cellsOf(record, columns);
    const reading = readRow((column) => cells.get(column) ?? "", record.line);
    const found = [...unnamed.map(unnamedColumn), ...("problems" in reading ? reading.problems : [])];
    if ("row" in reading && found.length === 0) rows.push(reading.row);
    else problems.push(...found.map((problem) => problemOfRow(record.line, problem)));
  }
  return { rows, problems };
}

export function problemOfRow(line: number, { column, message }: RowProblem): FileProblem {
  return { line, text: `Line ${line}${column === undefined ? "" : `, ${column}`}: ${message}` };
}

export function countedRows(count: number, { one, other }: RowNoun): string {
  return count === 1 ? `1 ${one}` : `${counts.format(count)} ${other}`;
}

export function shownCell(cell: string): string {
  const text = cell.length > shownCellLength ? `${cell.slice(0, shownCellLength)}…` : cell;
  return `"${text}"`;
}

function refused(problem: FileProblem): {
  readonly rows: readonly [];
  readonly problems: readonly FileProblem[];
} {
  return { rows: [], problems: [problem] };
}

function headerColumns<TColumn extends string>(
  header: CsvRecord,
  { columns: names, requiredColumns, columnAdvice }: CsvFileLayout<TColumn>,
): {
  readonly columns: readonly (TColumn | undefined)[];
  readonly problems: readonly FileProblem[];
} {
  const known = new Map(
    (Object.entries(names) as [TColumn, string][]).map(([column, name]) => [nameKey(name), column]),
  );
  const problems: FileProblem[] = [];
  const named = new Set<TColumn>();
  const refuse = (message: string) => problems.push(problemOfRow(header.line, { message }));
  const columns = header.cells.map((cell) => {
    const text = cell.trim();
    if (text === "") return undefined;
    const column = known.get(nameKey(text));
    if (column === undefined) {
      refuse(`${shownCell(text)} is not a column the import knows; ${columnAdvice}.`);
    } else if (named.has(column)) {
      refuse(`the column ${names[column]} appears twice.`);
    } else {
      named.add(column);
      return column;
    }
    return undefined;
  });
  for (const column of requiredColumns) {
    if (!named.has(column)) refuse(`the header line names no ${names[column]} column.`);
  }
  return { columns, problems };
}

function cellsOf<TColumn extends string>(
  record: CsvRecord,
  columns: readonly (TColumn | undefined)[],
): { readonly cells: ReadonlyMap<TColumn, string>; readonly unnamed: readonly string[] } {
  const cells = new Map<TColumn, string>();
  const unnamed: string[] = [];
  for (const [index, cell] of record.cells.entries()) {
    const column = columns[index];
    const text = cell.trim();
    if (column !== undefined) cells.set(column, text);
    else if (text !== "") unnamed.push(text);
  }
  return { cells, unnamed };
}

function unnamedColumn(text: string): RowProblem {
  return {
    message: `${shownCell(text)} stands in a column without a name. Name the column in the header line, or delete the cell.`,
  };
}
