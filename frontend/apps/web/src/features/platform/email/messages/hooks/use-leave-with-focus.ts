import { useLayoutEffect, useRef, type RefObject } from "react";

// A refreshed page can take an element away, and with it the focus it holds, so onLeave hears when the element that carries
// the returned ref leaves with focus. A new onLeave counts as leaving, so a caller keeps it the same between renders.
export function useLeaveWithFocus<TElement extends HTMLElement>(
  onLeave: (() => void) | undefined,
): RefObject<TElement | null> {
  const elementRef = useRef<TElement>(null);

  useLayoutEffect(() => {
    const element = elementRef.current;
    return () => {
      if (element !== null && element === document.activeElement) onLeave?.();
    };
  }, [onLeave]);

  return elementRef;
}
