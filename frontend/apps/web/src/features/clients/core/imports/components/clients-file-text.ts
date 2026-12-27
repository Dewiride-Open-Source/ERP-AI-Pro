import { formMessages } from "@/shared/forms/errors/form-messages";
import { countedRows } from "@/shared/imports/csv-file";
import type { ColumnHelp } from "@/shared/imports/file-chooser";
import { problemsText } from "@/shared/imports/import-text";

import { maxPaymentDays, usualPaymentDays } from "../../entry/forms/client.schema.ts";
import { deductionLabel } from "../../taxes/components/tax-text.ts";

import type { CheckedClientsFile } from "./checked-clients-file.ts";
import { clientsFile, deductionChoices, kindWords, type ClientsFileColumn } from "./clients-file.ts";

export const clientsFileLayout = `The first line names the columns, in any order, and each line after it is one client. A file holds at most ${countedRows(clientsFile.maxRows, clientsFile.noun)}.`;

export const nothingAdded =
  "No client of the file was added. Correct these lines in the file, then choose it again.";

const columnTexts: Readonly<Record<ClientsFileColumn, string>> = {
  kind: `${kindWords.registered}: in India with a GST number. ${kindWords.unregistered}: in India without one. ${kindWords.specialEconomicZone}: a unit or developer in a Special Economic Zone. ${kindWords.overseas}: outside India.`,
  gstin: `Its 15 characters. Needed for ${kindWords.registered} and ${kindWords.specialEconomicZone}, empty for the others. The ERP knows a client again by this number alone.`,
  legalName: "Needed. Printed on its invoices.",
  tradeName: "Optional. The name it does business under, when that is another one.",
  addressLine1: "Needed. Printed on its invoices.",
  addressLine2: "Optional.",
  city: "Needed. Outside India its state stands here too, such as Austin, TX.",
  stateCode: `Needed for ${kindWords.unregistered}: its name or its GST code, such as Maharashtra or 27. The GST number says it for the others in India. Empty for ${kindWords.overseas}.`,
  postalCode: `Needed in India, 6 digits. Optional for ${kindWords.overseas}. Excel drops a 0 at the start, so set the column to Text there first.`,
  countryCode: `Needed for ${kindWords.overseas}: its name or its two-letter code, such as Germany or DE.`,
  invoiceEmail: "Optional. One address.",
  phoneNumber:
    "Optional. With + and the country code, or a 10-digit Indian number with its area code. Excel can drop the +, so set the column to Text there first.",
  currency: `Needed for ${kindWords.overseas}: its three-letter code, such as USD. Clients in India are invoiced in rupees.`,
  paymentDays: `Days after the invoice date, from 0 to ${maxPaymentDays}. Empty counts as ${usualPaymentDays}.`,
  tan: "Optional. The number a client in India deducts tax at source under.",
  taxDeduction: `Optional, for clients in India: ${deductionChoices}. ${deductionLabel("nothing")} is for a client that pays in full; empty counts as not chosen yet.`,
};

// The messages of a form speak of sending it again, while a file is chosen again.
const uncheckedTexts: Readonly<Record<string, string>> = {
  [formMessages.pageOutOfDate]: "This page is out of date. Reload it, then choose the file again.",
  [formMessages.notSent]: "Choose it again.",
};

export const clientsFileColumnHelp: readonly ColumnHelp[] = (
  Object.entries(clientsFile.columns) as [ClientsFileColumn, string][]
).map(([key, column]) => ({ column, text: columnTexts[key] }));

export function clientsFileSummary(
  name: string,
  { added, known, problems }: Pick<CheckedClientsFile, "added" | "known" | "problems">,
): string {
  if (problems.length > 0) return problemsText(name, problems.length);
  if (added.length === 0) return `Every client of ${name} is there already, so there is nothing to add.`;
  const first = `${name} holds ${countedRows(added.length, { one: "new client", other: "new clients" })}.`;
  if (known.length === 0) return first;
  return known.length === 1
    ? `${first} 1 is there already and stays as it is.`
    : `${first} ${known.length} are there already and stay as they are.`;
}

export function withoutGstNumberText(clients: number): string | undefined {
  if (clients === 0) return undefined;
  return clients === 1
    ? "1 of the new clients has no GST number, so the ERP cannot tell whether it is there already. If it is, delete its line and choose the file again."
    : `${clients} of the new clients have no GST number, so the ERP cannot tell whether they are there already. If they are, delete their lines and choose the file again.`;
}

export function uncheckedFileText(name: string, message: string, reference: string | undefined): string {
  const told = `${name} could not be checked. ${uncheckedTexts[message] ?? message}`;
  return reference === undefined ? told : `${told} Reference: ${reference}`;
}

export function addClientsText(clients: number): string {
  return `Add ${countedRows(clients, clientsFile.noun)}`;
}

export function addedClientsText(added: number, known: number): string {
  const first = added === 0 ? "Added no clients." : `Added ${countedRows(added, clientsFile.noun)}.`;
  if (known === 0) return first;
  return known === 1
    ? `${first} 1 was there already and was left as it was.`
    : `${first} ${known} were there already and were left as they were.`;
}
