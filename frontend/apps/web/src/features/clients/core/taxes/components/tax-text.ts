import type { ClientKind, ClientTaxDeduction, GstTreatment } from "@dewiride/erp-api-client";

import { formatRupees } from "@/shared/format/money";

import type { Deduction, DeductionLimit, InvoiceGst } from "./taxes.ts";

export const taxesDescription =
  "What applies today. An invoice or a payment follows the law of its own date.";

export const taxesUnavailable = "The taxes of this client are not available.";

export const companyNumberMissing =
  "The company's GST number is not entered yet, so the ERP cannot tell which GST an invoice to this client carries.";

export const notChosen = "Not chosen yet";

export const deductionTitle = "Tax this client holds back (TDS)";

export const deductionSaved = "The tax this client holds back is saved.";

const treatmentLabels: Readonly<Record<GstTreatment, string>> = {
  centralAndStateTax: "CGST and SGST",
  centralAndUnionTerritoryTax: "CGST and UTGST",
  integratedTax: "IGST",
  zeroRated: "No GST",
};

const deductionLabels: Readonly<Record<ClientTaxDeduction, string>> = {
  technicalServices: "Technical services",
  professionalServices: "Professional services",
  contractWork: "Work under a contract",
  nothing: "Nothing",
};

const deductionHints: Readonly<Record<ClientTaxDeduction, string>> = {
  technicalServices: "Managerial, technical or consultancy work.",
  professionalServices: "The work of a profession, such as law, accountancy, engineering or architecture.",
  contractWork: "Work done under a contract, the supply of labour included.",
  nothing: "This client pays every invoice in full.",
};

export function treatmentLabel(treatment: GstTreatment): string {
  return treatmentLabels[treatment];
}

export function deductionLabel(deduction: ClientTaxDeduction): string {
  return deductionLabels[deduction];
}

export function deductionHint(deduction: ClientTaxDeduction, rate: number | undefined): string {
  return rate === undefined
    ? deductionHints[deduction]
    : `${percentText(rate)} today. ${deductionHints[deduction]}`;
}

export function percentText(rate: number): string {
  return `${rate}%`;
}

// Why an invoice carries the GST it does. The State of the client and the company's decide it for a client in India outside the
// Special Economic Zones, and the company's LUT for every other one.
export function gstReason(kind: ClientKind, place: string | undefined, gst: InvoiceGst): string {
  const { treatment, companyState, financialYear } = gst;
  if (kind === "overseas" || kind === "specialEconomicZone") {
    const clients = kind === "overseas" ? "clients outside India" : "SEZ units and developers";
    return treatment === "zeroRated"
      ? `Invoices to ${clients} go without GST under the company's LUT for ${financialYear}.`
      : `Invoices to ${clients} carry IGST while the company has no LUT for the financial year.`;
  }
  return treatment === "integratedTax"
    ? `This client is in ${place ?? "another State"}, the company in ${companyState}.`
    : `This client and the company are both in ${companyState}.`;
}

export function letterMissingText(financialYear: string): string {
  return `The company has no LUT for ${financialYear}. With one, invoices to this client go without GST.`;
}

export function deductionText({ chosen, rate }: Deduction): string {
  return rate === undefined ? deductionLabel(chosen) : `${deductionLabel(chosen)}, ${percentText(rate)}`;
}

// Tax is held back from the first payment on that passes a limit, so the sentence says up to where none is.
export function limitsText(limits: readonly DeductionLimit[]): string | undefined {
  const single = limits.find((limit) => limit.measure === "singlePayment");
  const year = limits.find((limit) => limit.measure === "paymentsOfTheYear");
  const conditions = [
    single === undefined ? undefined : `no single payment is over ${amountText(single.amount)}`,
    year === undefined
      ? undefined
      : `the payments of a financial year are ${amountText(year.amount)} or less in all`,
  ].filter((condition) => condition !== undefined);
  return conditions.length === 0 ? undefined : `Nothing is held back while ${conditions.join(" and ")}.`;
}

// The limits of the law are whole rupees, so paise show only if one ever has them.
function amountText(amount: number): string {
  return formatRupees(amount, { paise: !Number.isInteger(amount) });
}
