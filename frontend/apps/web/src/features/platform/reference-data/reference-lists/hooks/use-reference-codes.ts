import { useMemo, useState } from "react";

import { referenceCodes, type ReferenceCodes } from "../components/reference-codes";

import { useReferenceList, useReferenceToday } from "./use-reference-list";

// The page of a form reads its lists again after every save, and one that then fails to answer takes nothing away from a person
// who has the codes already.
export function useReferenceCodes(): ReferenceCodes | undefined {
  const countries = useReferenceList("countries");
  const indianStates = useReferenceList("indianStates");
  const currencies = useReferenceList("currencies");
  const today = useReferenceToday();
  const read = useMemo(
    () => referenceCodes({ countries, indianStates, currencies, today }),
    [countries, indianStates, currencies, today],
  );
  const [held, setHeld] = useState(read);
  if (read !== undefined && read !== held) setHeld(read);
  return read ?? held;
}
