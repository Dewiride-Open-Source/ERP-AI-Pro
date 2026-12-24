"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { Spinner } from "@dewiride/erp-ui/components/ui/spinner";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { cn } from "@dewiride/erp-ui/lib/utils";
import type { LucideIcon } from "lucide-react";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import { useEffect, useLayoutEffect, useRef, useState, useTransition } from "react";
import { toast } from "sonner";

import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import type { EmailActionOutcome, EmailActionRefusal } from "./email-text";

// The button acts at once, so it stays disabled until the page is interactive, and while its email is on its way it keeps
// focus and refuses a second press. A refusal shows beside it and is cleared by the next press, so a repeated refusal is
// announced again; it can widen a table's actions column and move out of view inside a table that scrolls sideways, so each
// new refusal is scrolled into view. A refreshed page can take the button away, and with it the focus it holds, so onLeave
// hears of a button that leaves with focus; a press focuses the button, because WebKit focuses no button that is clicked.
export function EmailAction({
  label,
  accessibleName,
  icon: Icon,
  send,
  onSent,
  onLeave,
  align,
  testId,
}: {
  label: string;
  accessibleName?: string | undefined;
  icon: LucideIcon;
  send: () => Promise<EmailActionOutcome>;
  onSent: () => void;
  onLeave?: (() => void) | undefined;
  align: "start" | "end";
  testId: string;
}) {
  const hydrated = useHydrated();
  const [pending, startAction] = useTransition();
  const [refusal, setRefusal] = useState<EmailActionRefusal>();
  const buttonRef = useRef<HTMLButtonElement>(null);
  const refusalRef = useRef<HTMLParagraphElement>(null);

  useLayoutEffect(() => {
    const button = buttonRef.current;
    return () => {
      if (button !== null && button === document.activeElement) onLeave?.();
    };
  }, [onLeave]);

  useEffect(() => {
    if (refusal !== undefined) refusalRef.current?.scrollIntoView({ block: "nearest", inline: "nearest" });
  }, [refusal]);

  const press = () => {
    if (pending) return;
    buttonRef.current?.focus();
    setRefusal(undefined);
    startAction(async () => {
      const outcome = await settle(send);
      if (!outcome.done) {
        setRefusal(outcome);
        return;
      }
      toast.success(outcome.message);
      onSent();
    });
  };

  return (
    <div className={cn("grid gap-1", align === "end" ? "justify-items-end" : "justify-items-start")}>
      <Button
        ref={buttonRef}
        type="button"
        variant="outline"
        size="sm"
        disabled={!hydrated}
        aria-label={accessibleName}
        aria-disabled={pending || undefined}
        aria-busy={pending || undefined}
        data-hydrating={hydrated ? undefined : ""}
        data-testid={testId}
        className="aria-disabled:opacity-50"
        onClick={press}
      >
        {pending ? (
          <Spinner data-icon="inline-start" aria-hidden="true" />
        ) : (
          <Icon data-icon="inline-start" aria-hidden />
        )}
        {label}
      </Button>
      {refusal === undefined ? null : (
        <p
          ref={refusalRef}
          role="alert"
          className="w-full max-w-72 text-sm whitespace-normal text-destructive in-data-[slot=table-cell]:min-w-48"
          data-testid={`${testId}-error`}
        >
          {refusal.message}
          {refusal.reference === undefined ? null : (
            <>
              {" "}
              Reference: <span className="font-mono break-all">{refusal.reference}</span>
            </>
          )}
        </p>
      )}
    </div>
  );
}

async function settle(send: () => Promise<EmailActionOutcome>): Promise<EmailActionOutcome> {
  try {
    return await send();
  } catch (error) {
    unstable_rethrow(error);
    const failed = rejectedActionState(error, unstable_isUnrecognizedActionError);
    return { done: false, message: failed.message, reference: failed.reference };
  }
}
