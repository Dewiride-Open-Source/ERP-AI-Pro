import { useRouter } from "next/navigation";
import { useCallback, useEffect, useRef } from "react";

const refreshDelays = [2_000, 5_000, 12_000];

// An email leaves a moment after the ERP is asked to send it, and the page cannot hear it go, so after an action the page
// reads itself again a few times, which is long enough for the ERP to have tried the email once. Another action starts the
// waits afresh.
export function useLaterRefreshes(): () => void {
  const router = useRouter();
  const timers = useRef<readonly number[]>([]);

  const stop = useCallback(() => {
    timers.current.forEach((timer) => window.clearTimeout(timer));
    timers.current = [];
  }, []);

  useEffect(() => stop, [stop]);

  return useCallback(() => {
    stop();
    timers.current = refreshDelays.map((delay) => window.setTimeout(() => router.refresh(), delay));
  }, [router, stop]);
}
