import { useCallback, useLayoutEffect, useRef } from "react";

// A deleted record leaves its list with the button that had focus, so once it has gone, focus moves to the element with the id,
// such as the list's heading. A region around that element has the focus when nothing in it does: Safari gives a clicked button
// none, and puts it on the page's main region. Focus that stayed on a control, as in a dialog the person opened while the
// deletion ran, is left where it is: moving it from an open dialog selects the text typed there, which the next key would replace.
export function useFocusAfterDeletion(id: string): () => void {
  const deleted = useRef(false);

  useLayoutEffect(
    () => () => {
      if (!deleted.current) return;
      queueMicrotask(() => {
        const next = document.getElementById(id);
        if (document.activeElement === null || document.activeElement.contains(next)) next?.focus();
      });
    },
    [id],
  );

  return useCallback(() => {
    deleted.current = true;
  }, []);
}
