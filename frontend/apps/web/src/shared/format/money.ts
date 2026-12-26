import { maxAmountScale } from "@dewiride/erp-ui/lib/indian-number";

export const rupees = "INR";

const withPaise = new Intl.NumberFormat("en-IN", { style: "currency", currency: rupees });

const wholeRupees = new Intl.NumberFormat("en-IN", {
  style: "currency",
  currency: rupees,
  maximumFractionDigits: 0,
});

interface MoneyFormats {
  readonly whole: Intl.NumberFormat;
  readonly withPart: Intl.NumberFormat;
}

const fewestDecimalsOfAPart = 2;

const byCurrency = new Map<string, MoneyFormats>();

export function formatRupees(amount: number, { paise = true }: { paise?: boolean } = {}): string {
  return (paise ? withPaise : wholeRupees).format(amount);
}

// The amount as it is stored: the decimals its currency usually shows are always there, and further ones are never rounded
// away, because the browser's idea of a currency's decimals differs from the ERP's for a few of them. Where the browser shows
// none, an amount that is not whole still has two of them, so half a forint does not read as a number cut short.
export function formatMoney(amount: number, currency: string): string {
  const { whole, withPart } = formatsOf(currency);
  return (Number.isInteger(amount) ? whole : withPart).format(amount);
}

// What stands before an amount of the currency: its sign, or its code when it has none in India.
export function currencySymbol(currency: string): string {
  const parts = formatsOf(currency).whole.formatToParts(0);
  return parts.find((part) => part.type === "currency")?.value ?? currency;
}

function formatsOf(currency: string): MoneyFormats {
  const known = byCurrency.get(currency);
  if (known !== undefined) return known;
  const options = { style: "currency", currency, maximumFractionDigits: maxAmountScale } as const;
  const whole = new Intl.NumberFormat("en-IN", options);
  const usualDecimals = whole.resolvedOptions().minimumFractionDigits ?? 0;
  const formats: MoneyFormats = {
    whole,
    withPart: new Intl.NumberFormat("en-IN", {
      ...options,
      minimumFractionDigits: Math.max(fewestDecimalsOfAPart, usualDecimals),
    }),
  };
  byCurrency.set(currency, formats);
  return formats;
}
