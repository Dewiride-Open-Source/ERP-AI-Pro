import { problemOfRow, type FileProblem } from "@/shared/imports/csv-file";
import { inLineOrder } from "@/shared/imports/import-text";

import { columnName, type ClientsFile, type ClientsFileRow } from "./clients-file.ts";

export interface ClientImportCheck {
  readonly known: readonly { readonly row: number; readonly legalName: string }[];
  readonly problems: readonly {
    readonly row: number;
    readonly member: string;
    readonly message: string;
  }[];
}

export interface KnownClient {
  readonly line: number;
  readonly gstin: string;
  readonly legalName: string;
}

export interface CheckedClientsFile {
  readonly rows: readonly ClientsFileRow[];
  readonly added: readonly ClientsFileRow[];
  readonly known: readonly KnownClient[];
  readonly problems: readonly FileProblem[];
}

// The ERP answers for the rows it was sent, by their place among them, so each answer is brought back to the line of its row.
export function checkedClientsFile(
  { rows, problems }: ClientsFile,
  check: ClientImportCheck,
): CheckedClientsFile {
  const names = new Map(check.known.map(({ row, legalName }) => [row, legalName]));
  const refused = new Set(check.problems.map(({ row }) => row));
  return {
    rows,
    added: rows.filter((_, row) => !names.has(row) && !refused.has(row)),
    known: rows.flatMap(({ line, client }, row) => {
      const legalName = names.get(row);
      return legalName === undefined ? [] : [{ line, gstin: client.gstin, legalName }];
    }),
    problems: inLineOrder([
      ...problems,
      ...check.problems.map(({ row, member, message }) => {
        const line = rows[row]?.line;
        return line === undefined
          ? { line, text: message }
          : problemOfRow(line, { column: columnName(member), message });
      }),
    ]),
  };
}
