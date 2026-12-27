"use client";

import { FormAlert } from "@dewiride/erp-ui/components/forms/form-alert";
import { SubmitButton } from "@dewiride/erp-ui/components/forms/submit-button";
import { CircleCheckIcon } from "lucide-react";
import type { Route } from "next";
import Link from "next/link";
import { useEffect, useId } from "react";
import type { FieldValues } from "react-hook-form";

import type { ActionForm } from "../forms/client/use-action-form";

import { fileCheckHeadingId } from "./file-check";

export interface ImportOutcome {
  readonly text: string;
  readonly href: Route;
  readonly link: string;
}

// The rows of a file are sent once all of them can be, and the outcome of the import takes the place and the focus of the
// button that sent them.
export function ImportForm({
  testId,
  sending: { pending, ready, onSubmit, alertRef, alert },
  onSending,
  note,
  button,
  outcome,
}: {
  testId: string;
  sending: Pick<ActionForm<FieldValues, unknown>, "pending" | "ready" | "onSubmit" | "alertRef" | "alert">;
  onSending: (sending: boolean) => void;
  note?: string | undefined;
  button: string;
  outcome: ImportOutcome | undefined;
}) {
  const noteId = useId();

  useEffect(() => {
    onSending(pending);
    return () => onSending(false);
  }, [pending, onSending]);

  return (
    <form
      noValidate
      method="post"
      onSubmit={onSubmit}
      aria-labelledby={fileCheckHeadingId(testId)}
      className="grid gap-4"
      data-testid={`${testId}-import-form`}
    >
      {alert ? <FormAlert ref={alertRef} {...alert} /> : null}
      {outcome === undefined ? (
        <>
          {note === undefined ? null : (
            <p
              id={noteId}
              className="rounded-md bg-info/10 px-3 py-2 text-sm text-info dark:bg-info/20"
              data-testid={`${testId}-import-note`}
            >
              {note}
            </p>
          )}
          <div>
            <SubmitButton
              pending={pending}
              ready={ready}
              aria-describedby={note === undefined ? undefined : noteId}
              data-testid={`${testId}-import`}
            >
              {button}
            </SubmitButton>
          </div>
        </>
      ) : (
        <div
          ref={focusOnArrival}
          role="status"
          tabIndex={-1}
          className="grid gap-2 rounded-lg border p-4 outline-none"
          data-testid={`${testId}-import-outcome`}
        >
          <p className="flex items-start gap-2 font-medium">
            <CircleCheckIcon className="mt-0.5 size-4 shrink-0 text-success" aria-hidden />
            {outcome.text}
          </p>
          <Link
            href={outcome.href}
            prefetch={false}
            className="w-fit rounded-sm text-primary underline-offset-4 focus-ring hover:underline"
          >
            {outcome.link}
          </Link>
        </div>
      )}
    </form>
  );
}

function focusOnArrival(element: HTMLDivElement | null): void {
  element?.focus();
}
