import type {
  ClientGstResponse,
  ClientTaxDeduction,
  ClientTaxesResponse,
  GstTreatment,
  TaxDeductionLimitMeasure,
  TaxDeductionResponse,
} from "@dewiride/erp-api-client";

export interface InvoiceGst {
  readonly treatment: GstTreatment;
  readonly companyState: string;
  readonly financialYear: string;
  readonly letterMissing: boolean;
}

export interface DeductionLimit {
  readonly measure: TaxDeductionLimitMeasure;
  readonly amount: number;
}

export interface Deduction {
  readonly chosen: ClientTaxDeduction;
  readonly rate: number | undefined;
  readonly provision: string | undefined;
  readonly limits: readonly DeductionLimit[];
}

export interface ClientTaxes {
  readonly gst: InvoiceGst | undefined;
  readonly deduction: Deduction | undefined;
}

// The rate of today for everything a client can hold back tax for.
export type DeductionRates = Partial<Readonly<Record<ClientTaxDeduction, number>>>;

export function clientTaxesOf({ gst, deduction }: ClientTaxesResponse): ClientTaxes {
  return { gst: gstOf(gst), deduction: deductionOf(deduction) };
}

// The generated client reads the API's null as an object without members, so the member the contract always sends tells them
// apart.
export function deductionOf(response: TaxDeductionResponse | null | undefined): Deduction | undefined {
  if (!response?.taxDeduction) return undefined;
  const { taxDeduction, rate, provision, limits } = response;
  return {
    chosen: taxDeduction,
    rate: rate ?? undefined,
    provision: provision ?? undefined,
    limits: (limits ?? []).flatMap(({ measure, amount }) =>
      measure && typeof amount === "number" ? [{ measure, amount }] : [],
    ),
  };
}

function gstOf(response: ClientGstResponse | null | undefined): InvoiceGst | undefined {
  if (!response?.treatment) return undefined;
  const { treatment, companyStateCode, companyStateName, financialYear, letterOfUndertakingMissing } =
    response;
  return {
    treatment,
    companyState: companyStateName ?? `State code ${companyStateCode}`,
    financialYear: financialYear ?? "",
    letterMissing: letterOfUndertakingMissing === true,
  };
}
