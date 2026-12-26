import type { ClientTaxDeduction } from "@dewiride/erp-api-client";
import { z } from "zod";

import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";

import { clientIdSchema, clientVersionSchema } from "../../entry/forms/client.schema.ts";

export const taxDeductions = [
  "technicalServices",
  "professionalServices",
  "contractWork",
  "nothing",
] as const satisfies readonly ClientTaxDeduction[];

export const taxDeductionSchema = z.object({
  id: clientIdSchema,
  taxDeduction: z.enum(taxDeductions, { error: "Choose what this client holds back tax for." }),
  version: clientVersionSchema,
});

export type TaxDeductionValues = z.input<typeof taxDeductionSchema>;

// No card is ticked while nothing has been chosen for the client.
export function taxDeductionValues(
  id: string,
  chosen: ClientTaxDeduction | undefined,
  version: string,
): Partial<TaxDeductionValues> {
  return { id, version, ...(chosen === undefined ? {} : { taxDeduction: chosen }) };
}

export const taxDeductionProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this client after the page was loaded. Reload the page, then try again.",
  "client.not-found": "This client no longer exists.",
};
