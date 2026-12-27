import type { FileRejection } from "@dewiride/erp-ui/components/upload/file-drop-zone";

import { formatBytes } from "../format/sizes.ts";
import { formInvalid, type FormState } from "../forms/state/form-state.ts";

import { countedRows, problemOfRow, type FileProblem, type ImportedFile } from "./csv-file.ts";
import type { FileTextRefusal } from "./file-text.ts";

export type FileRefusal = FileRejection | FileTextRefusal;

export interface SentRows {
  readonly member: string;
  readonly lines: readonly number[];
  readonly nothingSaved: string;
  readonly columnName?: ((field: string) => string | undefined) | undefined;
}

export function fileRefusalText(
  name: string,
  refusal: FileRefusal,
  { noun, maxRows, maxBytes }: ImportedFile,
): string {
  switch (refusal) {
    case "empty":
      return `${name} is empty. Choose a CSV file that holds ${noun.other}.`;
    case "too-large":
      return `${name} is larger than ${formatBytes(maxBytes)}, more than ${countedRows(maxRows, noun)} need. Split it into smaller files.`;
    case "unsupported-type":
    case "not-csv":
      return `${name} is not a CSV file. In Excel, save the sheet as CSV UTF-8 (Comma delimited), then choose that file.`;
    case "not-utf8":
      return `${name} is not saved as UTF-8 text. In Excel, save it as CSV UTF-8 (Comma delimited), then choose it again.`;
    case "unreadable":
      return `${name} could not be read. Choose it again.`;
  }
}

export function problemsText(name: string, problems: number): string {
  const counted = countedRows(problems, { one: "problem", other: "problems" });
  return `${name} has ${counted}, so it cannot be imported yet. Correct ${problems === 1 ? "it" : "them"} in the file, then choose it again.`;
}

// The API names a refused row by its place in the request, such as rates[3], and the request holds the rows of the file in
// their order, so each problem is named by the line of the file its row came from.
export function withFileLines(
  state: FormState,
  { member, lines, nothingSaved, columnName }: SentRows,
): FormState {
  if (state.status !== "invalid") return state;
  const general = [...state.formErrors];
  const lined: FileProblem[] = [];
  for (const [path, messages] of Object.entries(state.fieldErrors)) {
    const [list, row, field] = path.split(".");
    const line = list === member && row !== undefined ? lines[Number(row)] : undefined;
    for (const message of messages) {
      if (line === undefined) general.push(message);
      else
        lined.push(
          problemOfRow(line, { column: field === undefined ? undefined : columnName?.(field), message }),
        );
    }
  }
  return formInvalid({
    fieldErrors: {},
    formErrors: [nothingSaved, ...general, ...inLineOrder(lined).map(({ text }) => text)],
  });
}

export function inLineOrder(problems: readonly FileProblem[]): readonly FileProblem[] {
  return [...problems].sort((first, second) => (first.line ?? 0) - (second.line ?? 0));
}
