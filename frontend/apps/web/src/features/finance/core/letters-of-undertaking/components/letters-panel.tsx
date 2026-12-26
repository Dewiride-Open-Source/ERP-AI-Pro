"use client";

import { Badge } from "@dewiride/erp-ui/components/ui/badge";
import { Empty, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { PencilIcon, PlusIcon } from "lucide-react";
import { useCallback, useState } from "react";
import { toast } from "sonner";

import { useSavingDialog } from "@/shared/forms/client/use-saving-dialog";

import type { LetterOfUndertaking } from "../../gst-registration/components/gst-registration";
import { RegistrationButton } from "../../gst-registration/components/registration-button";

import { DeleteLetterAction, type LetterRefusal } from "./delete-letter-action";
import { LetterDialog, type LetterDialogTarget } from "./letter-dialog";
import { changeLetterLabel, missingThisYearText, noLetters } from "./letter-text";
import { letterOfThisYear, yearsWithoutLetter } from "./letter-years";

const addButtonId = "letters-of-undertaking-add";

function changeButtonId(year: string): string {
  return `letter-of-undertaking-${year}-change`;
}

export function LettersPanel({
  letters,
  currentYear,
  canChange,
  headingId,
}: {
  letters: readonly LetterOfUndertaking[];
  currentYear: string;
  canChange: boolean;
  headingId: string;
}) {
  const { open, saving, setOpen, setSaving, onOpenChange } = useSavingDialog();
  const [target, setTarget] = useState<LetterDialogTarget>();
  const [opening, setOpening] = useState(0);
  const years = yearsWithoutLetter({ currentYear, letters });

  const show = (next: LetterDialogTarget) => {
    setTarget(next);
    setOpening((count) => count + 1);
    setOpen(true);
  };
  // The LUT of the last year without one takes the add button away with it, though only once the page has been read again, so
  // focus goes to the heading at once.
  const saved = useCallback(
    (message: string) => {
      setTarget((shown) =>
        shown?.kind === "add" && shown.years.length === 1 ? { ...shown, returnFocusTo: headingId } : shown,
      );
      setOpen(false);
      toast.success(message);
    },
    [headingId, setOpen],
  );

  return (
    <div className="grid min-w-0 gap-4" data-testid="letters-panel">
      {letterOfThisYear({ currentYear, letters }) === undefined ? (
        <p
          className="rounded-md bg-warning/10 px-3 py-2 text-sm text-warning dark:bg-warning/20"
          data-testid="letter-missing"
        >
          {missingThisYearText(currentYear)}
        </p>
      ) : null}

      {canChange && years.length > 0 ? (
        <RegistrationButton
          id={addButtonId}
          icon={PlusIcon}
          size="sm"
          aria-haspopup="dialog"
          className="w-fit"
          data-testid="letters-add"
          onClick={() => show({ kind: "add", years, currentYear, returnFocusTo: addButtonId })}
        >
          Add an LUT
        </RegistrationButton>
      ) : null}

      {letters.length === 0 ? (
        <Empty className="border" data-testid="letters-empty">
          <EmptyHeader>
            <EmptyTitle>{noLetters}</EmptyTitle>
          </EmptyHeader>
        </Empty>
      ) : (
        <ul role="list" aria-labelledby={headingId} className="grid min-w-0 gap-3 xl:grid-cols-2">
          {letters.map((letter) => (
            <LetterItem
              key={letter.financialYear}
              letter={letter}
              current={letter.financialYear === currentYear}
              canChange={canChange}
              headingId={headingId}
              onChange={show}
            />
          ))}
        </ul>
      )}

      {canChange ? (
        <LetterDialog
          target={target}
          opening={opening}
          open={open}
          saving={saving}
          onOpenChange={onOpenChange}
          onSaved={saved}
          onSavingChange={setSaving}
        />
      ) : null}
    </div>
  );
}

function LetterItem({
  letter,
  current,
  canChange,
  headingId,
  onChange,
}: {
  letter: LetterOfUndertaking;
  current: boolean;
  canChange: boolean;
  headingId: string;
  onChange: (target: LetterDialogTarget) => void;
}) {
  const [refusal, setRefusal] = useState<LetterRefusal>();
  const { financialYear, number } = letter;

  return (
    <li className="grid min-w-0 content-start gap-3 rounded-lg border bg-card p-4" data-testid="letter">
      <div className="flex min-w-0 items-start gap-2">
        <div className="grid min-w-0 flex-1 gap-1">
          <p className="flex flex-wrap items-center gap-2 text-base font-medium">
            <span data-testid="letter-year">{financialYear}</span>
            {current ? <Badge variant="secondary">This year</Badge> : null}
          </p>
          <p className="font-mono text-sm wrap-anywhere text-muted-foreground" data-testid="letter-number">
            {number}
          </p>
        </div>
        {canChange ? (
          <div className="flex shrink-0 items-center gap-1">
            <RegistrationButton
              id={changeButtonId(financialYear)}
              icon={PencilIcon}
              variant="ghost"
              size="sm"
              aria-label={changeLetterLabel(financialYear)}
              aria-haspopup="dialog"
              data-testid="letter-change"
              onClick={() =>
                onChange({ kind: "change", letter, returnFocusTo: changeButtonId(financialYear) })
              }
            >
              <span className="max-sm:sr-only">Change</span>
            </RegistrationButton>
            <DeleteLetterAction
              financialYear={financialYear}
              focusAfterDeleteId={headingId}
              onRefusal={setRefusal}
            />
          </div>
        ) : null}
      </div>
      {refusal === undefined ? null : (
        <p role="alert" className="text-sm text-destructive" data-testid="letter-delete-error">
          {refusal.message}
          {refusal.reference === undefined ? null : (
            <>
              {" "}
              Reference: <span className="font-mono break-all">{refusal.reference}</span>
            </>
          )}
        </p>
      )}
    </li>
  );
}
