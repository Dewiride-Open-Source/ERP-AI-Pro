import "server-only";

import { currencyMinorUnits } from "@/features/platform/reference-data";
import { currencySymbol } from "@/shared/format/money";

import type { AmountStyle } from "../forms/engagement.schema";

export async function readAmountStyle(currency: string): Promise<AmountStyle> {
  return { minorUnits: await currencyMinorUnits(currency), symbol: currencySymbol(currency) };
}
