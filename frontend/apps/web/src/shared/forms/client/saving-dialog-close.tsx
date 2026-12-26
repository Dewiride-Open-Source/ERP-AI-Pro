"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { DialogClose } from "@dewiride/erp-ui/components/ui/dialog";
import { cn } from "@dewiride/erp-ui/lib/utils";
import { XIcon } from "lucide-react";
import type { ComponentProps } from "react";

export function SavingDialogClose({
  saving,
  className,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, "type" | "asChild"> & { saving: boolean }) {
  return (
    <DialogClose asChild>
      <Button
        {...props}
        type="button"
        aria-disabled={saving || undefined}
        className={cn("aria-disabled:opacity-50", className)}
      >
        {children}
      </Button>
    </DialogClose>
  );
}

export function SavingDialogCornerClose({ saving }: { saving: boolean }) {
  return (
    <SavingDialogClose saving={saving} variant="ghost" size="icon-sm" className="absolute top-2 right-2">
      <XIcon aria-hidden />
      <span className="sr-only">Close</span>
    </SavingDialogClose>
  );
}
