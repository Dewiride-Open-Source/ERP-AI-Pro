import { nameKey } from "@dewiride/erp-ui/lib/search/search-text";

import {
  appliesOn,
  type CountryItem,
  type CurrencyItem,
  type IndianStateItem,
  type ListRead,
} from "./reference-options.ts";

export interface ReferencePlace {
  readonly code: string;
  readonly name: string;
}

export interface ReferenceCodes {
  readonly stateOf: (text: string) => ReferencePlace | undefined;
  readonly countryOf: (text: string) => ReferencePlace | undefined;
  readonly currencyOf: (text: string) => string | undefined;
}

const commonCountryNames = new Intl.DisplayNames("en", { type: "region" });

// The list names a country in full, and no other name of it is as short as these three, which people write the most.
const everydayCountryNames: Readonly<Record<string, string>> = { UK: "GB", USA: "US", UAE: "AE" };

const digits = /\d+/g;

// A State, a country or a currency as a person writes it in a file, where nobody can choose it from a list: a State by its
// name, its GST code or both, whose leading 0 a spreadsheet drops; a country by its name in the list, its common English name
// or its code; a currency by its code. Without the lists nothing can be told, so there are no codes at all.
export function referenceCodes({
  countries,
  indianStates,
  currencies,
  today,
}: {
  readonly countries: ListRead<CountryItem>;
  readonly indianStates: ListRead<IndianStateItem>;
  readonly currencies: ListRead<CurrencyItem>;
  readonly today: string;
}): ReferenceCodes | undefined {
  if (countries.status !== "read" || indianStates.status !== "read" || currencies.status !== "read")
    return undefined;

  const states = indianStates.items.filter((state) => appliesOn(state, today));
  const countryByName = countriesByName(countries.items);
  const currencyCodes = new Set(currencies.items.map((currency) => currency.code));

  return {
    stateOf: (text) => {
      const code = (text.match(digits) ?? []).join("");
      const name = nameKey(text.replace(digits, ""));
      if (code === "" && name === "") return undefined;
      const state = states.find(
        (entry) =>
          (code === "" || entry.gstCode === code.padStart(2, "0")) &&
          (name === "" || nameKey(entry.name) === name),
      );
      return state === undefined ? undefined : { code: state.gstCode, name: state.name };
    },
    countryOf: (text) => countryByName.get(nameKey(text)),
    currencyOf: (text) => {
      const code = text.trim().toUpperCase();
      return currencyCodes.has(code) ? code : undefined;
    },
  };
}

function countriesByName(countries: readonly CountryItem[]): ReadonlyMap<string, ReferencePlace> {
  const byCode = new Map(countries.map((country) => [country.code, country]));
  const names = [
    ...countries.map((country) => [country.code, country] as const),
    ...countries.map((country) => [country.name, country] as const),
    ...countries.map((country) => [commonCountryNames.of(country.code) ?? country.code, country] as const),
    ...Object.entries(everydayCountryNames).map(([name, code]) => [name, byCode.get(code)] as const),
  ];
  const byName = new Map<string, ReferencePlace>();
  for (const [name, country] of names) {
    const key = nameKey(name);
    if (country !== undefined && !byName.has(key))
      byName.set(key, { code: country.code, name: country.name });
  }
  return byName;
}
