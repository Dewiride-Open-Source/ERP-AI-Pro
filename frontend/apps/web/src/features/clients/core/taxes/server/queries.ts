import "server-only";

import type { ClientTaxesResponse } from "@dewiride/erp-api-client";
import { cache } from "react";

import { callApi } from "@/shared/api/client";

import { deductionOf, type DeductionRates } from "../components/taxes";

export const readClientTaxes = cache((clientId: string): Promise<ClientTaxesResponse> =>
  callApi((client) => client.api.clients.core.clients.byId(clientId).taxes.get()),
);

export const readDeductionRates = cache(async (): Promise<DeductionRates> => {
  const { deductions } = await callApi((client) => client.api.clients.core.taxDeductions.get());
  return Object.fromEntries(
    (deductions ?? []).flatMap((response) => {
      const deduction = deductionOf(response);
      return deduction?.rate === undefined ? [] : [[deduction.chosen, deduction.rate]];
    }),
  );
});
