import { readCurrencies } from "../../reference-lists/server/queries";

// How many decimals an amount in the currency may have, for a form of another module that takes amounts in it; undefined
// when the list of currencies cannot be read, and the API then decides alone.
export async function currencyMinorUnits(code: string): Promise<number | undefined> {
  const list = await readCurrencies();
  return list.status === "read"
    ? list.items.find((currency) => currency.code === code)?.minorUnits
    : undefined;
}
