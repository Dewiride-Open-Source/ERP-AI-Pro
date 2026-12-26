import type { ComboboxOption } from "@dewiride/erp-ui/components/combobox/combobox";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import { useEffect, useState, useTransition } from "react";

import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import { personSearchSequence, type PauseTimer } from "../components/person-search-sequence";

export type PersonSearch = { readonly options: readonly ComboboxOption[] } | { readonly error: string };

export interface PersonSearchState {
  readonly text: string;
  readonly options: readonly ComboboxOption[];
  readonly loading: boolean;
  readonly failure: string | undefined;
  readonly search: (text: string) => void;
  readonly start: () => void;
}

type Found = { readonly options: readonly ComboboxOption[]; readonly failure: string | undefined };

const browserTimer: PauseTimer<ReturnType<typeof setTimeout>> = {
  set: (run, delay) => setTimeout(run, delay),
  clear: (handle) => clearTimeout(handle),
};

// Somebody chosen before the page opened is named in the field and listed from the start; the first search still asks for
// everybody, so the field opens on others to choose instead.
export function usePersonSearch(
  find: (text: string) => Promise<PersonSearch>,
  chosen?: ComboboxOption,
): PersonSearchState {
  const [text, setText] = useState(chosen?.label ?? "");
  const [found, setFound] = useState<Found>({
    options: chosen === undefined ? [] : [chosen],
    failure: undefined,
  });
  const [waiting, setWaiting] = useState(false);
  const [searching, startSearch] = useTransition();
  const [sequence] = useState(() => personSearchSequence(browserTimer));

  useEffect(() => () => sequence.stop(), [sequence]);

  const send = (query: string) => {
    const ticket = sequence.ticket();
    startSearch(async () => {
      let answer: PersonSearch;
      try {
        answer = await find(query);
      } catch (error) {
        unstable_rethrow(error);
        answer = { error: rejectedActionState(error, unstable_isUnrecognizedActionError).message };
      }
      if (!sequence.isLatest(ticket)) return;
      setFound(
        "options" in answer
          ? { options: answer.options, failure: undefined }
          : { options: [], failure: answer.error },
      );
    });
  };

  const search = (next: string) => {
    setText(next);
    setWaiting(true);
    sequence.afterPause(() => {
      setWaiting(false);
      send(next);
    });
  };

  const start = () => {
    if (!sequence.started()) send("");
  };

  return {
    text,
    options: found.options,
    loading: waiting || searching,
    failure: found.failure,
    search,
    start,
  };
}
