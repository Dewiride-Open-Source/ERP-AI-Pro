import { expect, type APIRequestContext } from "@playwright/test";
import { randomUUID } from "node:crypto";

import { dayInIndia } from "../dates";
import type { SignedInApi } from "../test";

// The company has one GST registration, and every project, theme and worker writes into one database, so the tests that change it
// or depend on it take this lock: no two of them run at the same time.
export const companyGstLock = "company-gst";

export const gstRegistrationApi = "/api/finance/core/gst-registration";

export const lettersApi = `${gstRegistrationApi}/letters-of-undertaking`;

export const companyGstResetsApi = "/api/__test/company-gst/resets";

export type EnteredLetter = {
  readonly financialYear: string;
  readonly number: string;
  readonly version: string;
};

export type CompanyRegistration = {
  readonly gstin: string | null;
  readonly stateCode: string | null;
  readonly stateName: string | null;
  readonly currentFinancialYear: string;
  readonly lettersOfUndertaking: readonly EnteredLetter[];
  readonly version: string | null;
};

export function letterApi(financialYear: string): string {
  return `${lettersApi}/${financialYear}`;
}

// The financial year runs from April to March, in India's time; a positive number of years counts forward from the current one.
export function financialYear(yearsFromCurrent = 0): string {
  const [year = "", month = ""] = dayInIndia().split("-");
  const start = Number(year) - (Number(month) < 4 ? 1 : 0) + yearsFromCurrent;
  return `${start}-${String((start + 1) % 100).padStart(2, "0")}`;
}

// Nobody can take the company's number away again, and a retried test meets what its earlier attempt left, so a test starts from
// a company without one.
export async function resetCompanyGst(request: APIRequestContext | SignedInApi): Promise<void> {
  const response = await request.post(companyGstResetsApi);
  expect(response.status(), "the reset of the company's GST registration").toBe(204);
}

export async function readCompanyGst(api: SignedInApi): Promise<CompanyRegistration> {
  const response = await api.get(gstRegistrationApi);
  expect(response.status(), "the company's GST registration").toBe(200);
  return (await response.json()) as CompanyRegistration;
}

export async function enterCompanyGstin(api: SignedInApi, gstin: string): Promise<CompanyRegistration> {
  const response = await api.post(gstRegistrationApi, {
    headers: { "Idempotency-Key": randomUUID() },
    data: { gstin },
  });
  expect(response.status(), `the company's GST number ${gstin}`).toBe(201);
  return (await response.json()) as CompanyRegistration;
}

export async function changeCompanyGstin(
  api: SignedInApi,
  gstin: string,
  version: string | null,
): Promise<CompanyRegistration> {
  const response = await api.put(gstRegistrationApi, { data: { gstin, version } });
  expect(response.status(), `the company's new GST number ${gstin}`).toBe(200);
  return (await response.json()) as CompanyRegistration;
}

export async function enterLetter(
  api: SignedInApi,
  year: string,
  number: string,
): Promise<CompanyRegistration> {
  const response = await api.post(lettersApi, {
    headers: { "Idempotency-Key": randomUUID() },
    data: { financialYear: year, number },
  });
  expect(response.status(), `the LUT for ${year}`).toBe(201);
  return (await response.json()) as CompanyRegistration;
}

export async function changeLetter(
  api: SignedInApi,
  year: string,
  number: string,
  version: string | undefined,
): Promise<CompanyRegistration> {
  const response = await api.put(letterApi(year), { data: { number, version } });
  expect(response.status(), `the new number of the LUT for ${year}`).toBe(200);
  return (await response.json()) as CompanyRegistration;
}

export async function removeLetter(api: SignedInApi, year: string): Promise<void> {
  const response = await api.delete(letterApi(year));
  expect(response.status(), `the removal of the LUT for ${year}`).toBe(204);
}
