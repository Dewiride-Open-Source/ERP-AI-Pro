"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { keepFocus } from "@dewiride/erp-ui/lib/pointer/keep-focus";
import { PlusIcon, XIcon } from "lucide-react";
import { useId, type ReactNode } from "react";

import { useFocusAfterDeletion } from "@/shared/feedback/use-focus-after-deletion";

import { maxAmountRows } from "../forms/engagement.schema";

// The rates or the milestones of the contract. Each stands in a frame of its own rather than on a line of a table, so its boxes
// keep their labels and messages on a narrow screen.
export function AmountRows({
  add,
  full,
  addButtonId,
  count,
  onAdd,
  testId,
  children,
}: {
  add: string;
  full: string;
  addButtonId: string;
  count: number;
  onAdd: () => void;
  testId: string;
  children: ReactNode;
}) {
  const fullId = useId();
  const isFull = count >= maxAmountRows;

  return (
    <div className="grid min-w-0 gap-3" data-testid={testId}>
      <ul role="list" className="grid min-w-0 gap-3">
        {children}
      </ul>
      <Button
        id={addButtonId}
        type="button"
        variant="outline"
        size="sm"
        className="w-fit"
        disabled={isFull}
        aria-describedby={isFull ? fullId : undefined}
        data-testid={`${testId}-add`}
        onMouseDown={keepFocus}
        onClick={onAdd}
      >
        <PlusIcon data-icon="inline-start" aria-hidden />
        {add}
      </Button>
      {isFull ? (
        <p id={fullId} className="text-sm text-muted-foreground">
          {full}
        </p>
      ) : null}
    </div>
  );
}

// The contract needs one row at least, so a row on its own has nothing to remove.
export function AmountRow({
  title,
  removable,
  onRemove,
  addButtonId,
  testId,
  children,
}: {
  title: string;
  removable: boolean;
  onRemove: () => void;
  addButtonId: string;
  testId: string;
  children: ReactNode;
}) {
  const titleId = useId();
  const focusAfterRemoval = useFocusAfterDeletion(addButtonId);

  return (
    <li className="min-w-0 rounded-lg border p-4" data-testid={testId}>
      <div role="group" aria-labelledby={titleId} className="grid min-w-0 gap-3">
        <div className="flex min-h-7 items-center justify-between gap-3">
          <h3 id={titleId} className="text-sm font-medium">
            {title}
          </h3>
          {removable ? (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              aria-label={`Remove ${title.toLowerCase()}`}
              data-testid={`${testId}-remove`}
              onMouseDown={keepFocus}
              onClick={() => {
                focusAfterRemoval();
                onRemove();
              }}
            >
              <XIcon data-icon="inline-start" aria-hidden />
              Remove
            </Button>
          ) : null}
        </div>
        {children}
      </div>
    </li>
  );
}
