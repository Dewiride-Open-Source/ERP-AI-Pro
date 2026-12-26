"use client";

import { Combobox, type ComboboxProps } from "@dewiride/erp-ui/components/combobox/combobox";

import { noChoiceMessage } from "../../positions/components/move-text";

import type { DesignationChoices } from "./designation-choices";

export type DesignationPickerProps = Omit<
  ComboboxProps,
  "options" | "emptyMessage" | "loading" | "loadingMessage" | "filter"
> & { choices: DesignationChoices };

export function DesignationPicker({ choices, ...comboboxProps }: DesignationPickerProps) {
  return (
    <Combobox
      {...comboboxProps}
      options={choices.options}
      emptyMessage={
        choices.readable
          ? noChoiceMessage("designation", choices.options.length)
          : "The list of designations could not be read. Try again later."
      }
    />
  );
}
