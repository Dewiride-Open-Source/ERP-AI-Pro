import type { ClientKind } from "@dewiride/erp-api-client";
import { normaliseIdentifier } from "@dewiride/erp-ui/lib/identifiers";
import { nameKey } from "@dewiride/erp-ui/lib/search/search-text";

import type { ReferenceCodes } from "@/features/platform/reference-data";
import {
  readCsvFile,
  shownCell,
  type CellOf,
  type CsvFile,
  type CsvFileLayout,
  type RowProblem,
} from "@/shared/imports/csv-file";

import { clientKinds } from "../../clients/lists/clients.list.ts";
import { everyKindSchema, stateCodeOf, usualPaymentDays } from "../../entry/forms/client.schema.ts";
import { deductionLabel } from "../../taxes/components/tax-text.ts";
import { taxDeductions } from "../../taxes/forms/tax-deduction.schema.ts";
import {
  importedClientSchema,
  maxImportedClients,
  type ImportedClientValues,
} from "../forms/client-import.schema.ts";

export type ClientsFileColumn = keyof ImportedClientValues;

export interface ClientsFileRow {
  readonly line: number;
  readonly client: ImportedClientValues;
  readonly place: string | undefined;
}

export type ClientsFile = CsvFile<ClientsFileRow>;

interface ClientReading {
  readonly client: ImportedClientValues;
  readonly place: string | undefined;
  readonly mistakes: RowMistakes;
}

interface Place {
  readonly code: string;
  readonly name: string;
}

export const clientsFile: CsvFileLayout<ClientsFileColumn> = {
  columns: {
    kind: "Kind of client",
    gstin: "GST number",
    legalName: "Legal name",
    tradeName: "Trade name",
    addressLine1: "Address line 1",
    addressLine2: "Address line 2",
    city: "City",
    stateCode: "State",
    postalCode: "PIN or postal code",
    countryCode: "Country",
    invoiceEmail: "Email for invoices",
    phoneNumber: "Phone",
    currency: "Currency",
    paymentDays: "Payment due, in days",
    tan: "TAN",
    taxDeduction: "Tax held back (TDS)",
  },
  requiredColumns: ["kind", "legalName", "addressLine1", "city"],
  columnAdvice: "delete the column, or give it a name of the sample file",
  noun: { one: "client", other: "clients" },
  maxRows: maxImportedClients,
  maxBytes: 524_288,
};

export const kindWords: Readonly<Record<ClientKind, string>> = {
  registered: "Registered",
  unregistered: "Unregistered",
  specialEconomicZone: "SEZ",
  overseas: "Overseas",
};

export const exampleMark = "Example:";

const oneOf = new Intl.ListFormat("en-IN", { type: "disjunction" });

export const kindChoices = oneOf.format(clientKinds.map((kind) => kindWords[kind]));

export const deductionChoices = oneOf.format(taxDeductions.map((choice) => deductionLabel(choice)));

// Excel writes a long number the way a narrow cell shows it, so the digits it leaves out are gone from the file.
const shortenedNumber = /^\d(?:\.\d+)?E\+\d+$/i;

const columnsNotAsked: Readonly<Record<ClientKind, readonly ClientsFileColumn[]>> = {
  registered: [],
  unregistered: ["gstin"],
  specialEconomicZone: [],
  overseas: ["gstin", "stateCode", "tan", "taxDeduction"],
};

// A client of a file is held to the rules of the form for one client, and the mistakes of a row are told together, so one look
// at the file corrects them all. What the kind of a client does not have is a mistake too, never left out in silence.
export function readClientsFile(text: string, codes: ReferenceCodes): ClientsFile {
  const firstLines = new Map<string, number>();
  return readCsvFile(text, clientsFile, (cell, line) => {
    if (cell("legalName").startsWith(exampleMark)) {
      const message =
        "this is an example of the sample file. Delete the line, or write a client of your own in its place.";
      return { problems: [{ message }] };
    }
    const kind = clientKinds.find((candidate) => nameKey(kindWords[candidate]) === nameKey(cell("kind")));
    if (kind === undefined) return { problems: mistakesWithoutKind(cell).inColumnOrder() };

    const { client, place, mistakes } = readClient(kind, cell, codes);
    const firstLine = client.gstin === "" ? undefined : firstLines.get(client.gstin);
    if (firstLine !== undefined) mistakes.tell("gstin", `Line ${firstLine} has the same GST number.`);
    else if (client.gstin !== "") firstLines.set(client.gstin, line);
    const problems = mistakes.inColumnOrder();
    return problems.length === 0 ? { row: { line, client, place } } : { problems };
  });
}

export function columnName(member: string): string | undefined {
  return isColumn(member) ? clientsFile.columns[member] : undefined;
}

// The first mistake of a column is the one told, as a box of the form shows one message.
class RowMistakes {
  private readonly messages = new Map<ClientsFileColumn, string>();

  tell(column: ClientsFileColumn, message: string | undefined): void {
    if (message !== undefined && !this.messages.has(column)) this.messages.set(column, message);
  }

  tellIssues(
    issues: readonly { readonly path: readonly PropertyKey[]; readonly message: string }[] = [],
  ): void {
    for (const { path, message } of issues) {
      const member = String(path[0]);
      if (isColumn(member)) this.tell(member, message);
    }
  }

  inColumnOrder(): readonly RowProblem[] {
    return (Object.entries(clientsFile.columns) as [ClientsFileColumn, string][]).flatMap(([key, column]) => {
      const message = this.messages.get(key);
      return message === undefined ? [] : [{ column, message }];
    });
  }
}

// Which of the other columns a client has follows from its kind, so without one the row is checked for what every kind has.
function mistakesWithoutKind(cell: CellOf<ClientsFileColumn>): RowMistakes {
  const mistakes = new RowMistakes();
  mistakes.tell("kind", kindProblem(cell("kind")));
  mistakes.tell("phoneNumber", shortenedPhoneProblem(cell("phoneNumber")));
  mistakes.tellIssues(everyKindSchema.safeParse(everyKindCells(cell)).error?.issues);
  return mistakes;
}

function readClient(kind: ClientKind, cell: CellOf<ClientsFileColumn>, codes: ReferenceCodes): ClientReading {
  const mistakes = new RowMistakes();
  const notAsked = columnsNotAsked[kind];
  for (const column of notAsked) if (cell(column) !== "") mistakes.tell(column, notAskedText(kind, column));

  const abroad = kind === "overseas";
  const gstin = notAsked.includes("gstin") ? "" : identifier(cell("gstin"));
  const state = codes.stateOf(cell("stateCode"));
  const country = codes.countryOf(cell("countryCode"));
  const currency = codes.currencyOf(cell("currency"));
  const gstCode = stateCodeOf(gstin);
  const registeredIn = codes.stateOf(gstCode ?? "");
  const taxDeduction = taxDeductions.find(
    (choice) => nameKey(deductionLabel(choice)) === nameKey(cell("taxDeduction")),
  );

  mistakes.tell("phoneNumber", shortenedPhoneProblem(cell("phoneNumber")));
  if (abroad) {
    if (country === undefined) mistakes.tell("countryCode", countryProblem(cell("countryCode")));
    if (currency === undefined) mistakes.tell("currency", currencyProblem(cell("currency")));
    mistakes.tell("phoneNumber", phoneAbroadProblem(cell("phoneNumber")));
  } else {
    mistakes.tell("stateCode", stateProblem(kind, cell("stateCode"), state, registeredIn));
    if (cell("countryCode") !== "" && country?.code !== "IN")
      mistakes.tell("countryCode", "This kind of client is in India. Write India or leave it empty.");
    if (cell("currency") !== "" && currency !== "INR")
      mistakes.tell("currency", "Invoices to a client in India are in rupees. Write INR or leave it empty.");
    if (cell("taxDeduction") !== "" && taxDeduction === undefined)
      mistakes.tell(
        "taxDeduction",
        `${shownCell(cell("taxDeduction"))} is none of the choices. Write ${deductionChoices}, or leave it empty.`,
      );
  }

  const client: ImportedClientValues = {
    ...everyKindCells(cell),
    kind,
    gstin,
    stateCode: kind === "unregistered" ? (state?.code ?? "") : "",
    postalCode: cell("postalCode"),
    countryCode: abroad ? (country?.code ?? "") : "",
    currency: abroad ? (currency ?? "") : "",
    tan: abroad ? "" : cell("tan"),
    ...(abroad || taxDeduction === undefined ? {} : { taxDeduction }),
  };
  mistakes.tellIssues(importedClientSchema.safeParse(client).error?.issues);
  if (gstCode !== null && registeredIn === undefined)
    mistakes.tell(
      "gstin",
      "The first two digits of the GSTIN are the GST code of no State or Union Territory today.",
    );
  return { client, place: placeName(kind, { state, country, registeredIn }), mistakes };
}

function everyKindCells(cell: CellOf<ClientsFileColumn>) {
  return {
    legalName: cell("legalName"),
    tradeName: cell("tradeName"),
    addressLine1: cell("addressLine1"),
    addressLine2: cell("addressLine2"),
    city: cell("city"),
    invoiceEmail: cell("invoiceEmail"),
    phoneNumber: cell("phoneNumber"),
    paymentDays: cell("paymentDays") === "" ? usualPaymentDays : cell("paymentDays"),
  };
}

function placeName(
  kind: ClientKind,
  places: Readonly<Record<"state" | "country" | "registeredIn", Place | undefined>>,
): string | undefined {
  if (kind === "overseas") return places.country?.name;
  return (kind === "unregistered" ? places.state : places.registeredIn)?.name;
}

function kindProblem(text: string): string {
  return text === ""
    ? `Write the kind of client: ${kindChoices}.`
    : `${shownCell(text)} is no kind of client. Write ${kindChoices}.`;
}

function notAskedText(kind: ClientKind, column: ClientsFileColumn): string {
  if (kind === "unregistered")
    return "An unregistered client has no GST number. Leave it empty, or write Registered as the kind of client.";
  const empty = "Leave this empty for a client outside India.";
  return column === "stateCode" ? `${empty} Its state stands with the city, such as Austin, TX.` : empty;
}

// The State of a client with a GST number is the one its first two digits name, so the file may leave it out but not
// contradict it.
function stateProblem(
  kind: ClientKind,
  text: string,
  state: Place | undefined,
  registeredIn: Place | undefined,
): string | undefined {
  if (text === "") return kind === "unregistered" ? "Write the State or Union Territory." : undefined;
  if (state === undefined)
    return `${shownCell(text)} is no State or Union Territory today. Write its name or its GST code, such as Maharashtra or 27.`;
  return registeredIn === undefined || registeredIn.code === state.code
    ? undefined
    : `The GST number is one of ${registeredIn.name}. Correct one of the two, or leave the State empty.`;
}

function countryProblem(text: string): string {
  return text === ""
    ? "Write the country."
    : `${shownCell(text)} is no country the ERP knows by that name. Write its two-letter code, such as DE for Germany.`;
}

function currencyProblem(text: string): string {
  return text === ""
    ? "Write the currency."
    : `${shownCell(text)} is no currency the ERP knows. Write its three-letter code, such as USD.`;
}

function shortenedPhoneProblem(text: string): string | undefined {
  return shortenedNumber.test(text)
    ? "Excel has shortened this number. Set the column to Text in Excel, write the number again, then save the file."
    : undefined;
}

// A number without a country code is read as an Indian one, which the number of a client outside India is only because Excel
// has dropped its +.
function phoneAbroadProblem(text: string): string | undefined {
  return text === "" || text.startsWith("+")
    ? undefined
    : "Write + and the country code, such as +1 202 555 0143. When Excel drops the +, set the column to Text first.";
}

function identifier(text: string): string {
  return normaliseIdentifier(text, Math.max(text.length, 1));
}

function isColumn(member: string): member is ClientsFileColumn {
  return Object.hasOwn(clientsFile.columns, member);
}
