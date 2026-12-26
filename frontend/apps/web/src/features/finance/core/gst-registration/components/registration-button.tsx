"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { Spinner } from "@dewiride/erp-ui/components/ui/spinner";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { cn } from "@dewiride/erp-ui/lib/utils";
import type { LucideIcon } from "lucide-react";
import type { ComponentProps } from "react";

// The button opens a dialog, so it stays disabled until the page is interactive, when the dialog can open; while the action the
// dialog confirmed runs, it keeps focus and refuses a second one.
export function RegistrationButton({
  icon: Icon,
  pending = false,
  className,
  onClick,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, "type" | "disabled"> & { icon: LucideIcon; pending?: boolean }) {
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
