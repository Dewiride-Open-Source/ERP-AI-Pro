import { useCallback, useLayoutEffect, useRef } from "react";

// An email's button leaves before the rows of the refreshed page are drawn, and the list draws each email twice, as a row
// and as a card, of which it shows one; so once the refreshed rows are in, focus goes to the shown copy of the email's
// subject, and to the heading when the email has left the page.
export function useEmailFocus(rows: unknown, headingId: string): (emailId: string) => void {
  const leftEmail = useRef<string | undefined>(undefined);

  useLayoutEffect(() => {
    const emailId = leftEmail.current;
    if (emailId === undefined) return;
    leftEmail.current = undefined;
    const subjects = document.querySelectorAll<HTMLElement>(`[data-email-subject="${CSS.escape(emailId)}"]`);
    const shown = [...subjects].find((subject) => subject.getClientRects().length > 0);
    (shown ?? document.getElementById(headingId))?.focus();
  }, [rows, headingId]);

  return useCallback((emailId: string) => {
    leftEmail.current = emailId;
  }, []);
}
