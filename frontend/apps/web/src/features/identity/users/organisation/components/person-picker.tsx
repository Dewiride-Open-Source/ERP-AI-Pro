"use client";

import {
  Combobox,
  type ComboboxOption,
  type ComboboxProps,
} from "@dewiride/erp-ui/components/combobox/combobox";

import { usePersonSearch, type PersonSearch } from "../hooks/use-person-search";

export type PersonPickerProps = Omit<
  ComboboxProps,
  "options" | "inputValue" | "onInputValueChange" | "loading" | "emptyMessage"
> & {
  find: (text: string) => Promise<PersonSearch>;
  chosen?: ComboboxOption | undefined;
  emptyMessage?: string | undefined;
};

// The people come from a search on the server as the person types, and the first page of them as soon as the field takes
// focus, so a short organisation can be picked from without typing. A form that opens with somebody chosen names them in
// `chosen`, because the value alone is their id.
export function PersonPicker({
  find,
  chosen,
  emptyMessage = "No active person matches.",
  onFocus,
  ...comboboxProps
}: PersonPickerProps) {
  const people = usePersonSearch(find, chosen);

  return (
    <Combobox
      {...comboboxProps}
      options={people.options}
      inputValue={people.text}
      onInputValueChange={people.search}
      loading={people.loading}
      emptyMessage={people.failure ?? emptyMessage}
      onFocus={(event) => {
        people.start();
        onFocus?.(event);
      }}
    />
  );
}
