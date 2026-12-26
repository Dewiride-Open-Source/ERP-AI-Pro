"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { Spinner } from "@dewiride/erp-ui/components/ui/spinner";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { cn } from "@dewiride/erp-ui/lib/utils";
import type { LucideIcon } from "lucide-react";
import { unstable_isUnrecognizedActionError, unstable_rethrow } from "next/navigation";
import type { ComponentProps } from "react";

import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import type { ClientActionRefusal } from "./client-action-text";

export async function settleClientAction<TOutcome>(
  action: () => Promise<TOutcome>,
): Promise<TOutcome | ClientActionRefusal> {
  try {
    return await action();
  } catch (error) {
    unstable_rethrow(error);
    const failed = rejectedActionState(error, unstable_isUnrecognizedActionError);
    return { done: false, message: failed.message, reference: failed.reference };
  }
}

// The button opens a dialog, so it stays disabled until the page is interactive, when the dialog can open; while the action
// it confirmed runs, it keeps focus and refuses a second one.
export function ClientActionButton({
  pending,
  icon: Icon,
  className,
  onClick,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, "type" | "disabled"> & { pending: boolean; icon: LucideIcon }) {
  const hydrated = useHydrated();

  return (
    <Button
      {...props}
      type="button"
      disabled={!hydrated}
      aria-disabled={pending || undefined}
      aria-busy={pending || undefined}
      data-hydrating={hydrated ? undefined : ""}
      className={cn("aria-disabled:opacity-50", className)}
      onClick={(event) => {
        if (pending) {
          event.preventDefault();
          return;
        }
        onClick?.(event);
      }}
    >
      {pending ? (
        <Spinner data-icon="inline-start" aria-hidden="true" />
      ) : (
        <Icon data-icon="inline-start" aria-hidden />
      )}
      {children}
    </Button>
  );
}

// The confirmation has closed by the time the API answers, so a refusal is shown beside the button that asked for the action,
// and announced as it appears.
export function ClientActionRefusalMessage({
  refusal,
  testId,
}: {
  refusal: ClientActionRefusal;
  testId: string;
}) {
  return (
    <p role="alert" className="text-sm text-destructive" data-testid={testId}>
      {refusal.message}
      {refusal.reference === undefined ? null : (
        <>
          {" "}
          Reference: <span className="font-mono break-all">{refusal.reference}</span>
        </>
      )}
    </p>
  );
}
