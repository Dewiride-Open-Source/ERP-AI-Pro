"use client";

import { useRouter } from "next/navigation";
import { createContext, use, useCallback, useEffect, useRef, type ReactNode } from "react";

const refreshDelays = [2_000, 5_000, 12_000];

const LaterRefreshesContext = createContext<(() => void) | null>(null);

// An email leaves a moment after the ERP is asked to send it, and the page cannot hear it go, so after an action the page
// reads itself again a few times, which is long enough for the ERP to have tried the email once. Another action starts the
// waits afresh. The provider stands above everything a reading that fails replaces, so the next reading repairs the page;
// without a network a reading is skipped, because the router answers one that cannot reach the web server by loading the
// whole page, which ends at the browser's own error page.
export function LaterRefreshesProvider({ children }: Readonly<{ children: ReactNode }>) {
  const router = useRouter();
  const timers = useRef<readonly number[]>([]);

  const stop = useCallback(() => {
    timers.current.forEach((timer) => window.clearTimeout(timer));
    timers.current = [];
  }, []);

  useEffect(() => stop, [stop]);

  const refreshLater = useCallback(() => {
    stop();
    timers.current = refreshDelays.map((delay) =>
      window.setTimeout(() => {
        if (navigator.onLine) router.refresh();
      }, delay),
    );
  }, [router, stop]);

  return <LaterRefreshesContext value={refreshLater}>{children}</LaterRefreshesContext>;
}

export function useLaterRefreshes(): () => void {
  const refreshLater = use(LaterRefreshesContext);
  if (refreshLater === null) throw new Error("useLaterRefreshes needs a LaterRefreshesProvider above it.");
  return refreshLater;
}
