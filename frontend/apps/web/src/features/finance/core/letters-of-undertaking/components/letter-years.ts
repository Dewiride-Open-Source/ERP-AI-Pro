import type {
  GstRegistration,
  LetterOfUndertaking,
} from "../../gst-registration/components/gst-registration.ts";

const firstLetterYear = 2017;

const yearLabel = /^(\d{4})-\d{2}$/;

type Letters = Pick<GstRegistration, "currentYear" | "letters">;

// The financial years an LUT can still be added for, the latest first: from the first year of GST to the year after the current
// one, whose LUT the GST portal takes before the year begins.
export function yearsWithoutLetter({ currentYear, letters }: Letters): readonly string[] {
  const entered = new Set(letters.map((letter) => letter.financialYear));
  const last = startOf(currentYear) + 1;
  return Array.from({ length: Math.max(last - firstLetterYear + 1, 0) }, (_, index) =>
    labelOf(last - index),
  ).filter((year) => !entered.has(year));
}

export function letterOfThisYear({ currentYear, letters }: Letters): LetterOfUndertaking | undefined {
  return letters.find((letter) => letter.financialYear === currentYear);
}

function startOf(year: string): number {
  const start = yearLabel.exec(year)?.[1];
  if (start === undefined) throw new TypeError(`${year} is not the label of a financial year.`);
  return Number(start);
}

function labelOf(start: number): string {
  return `${start}-${String((start + 1) % 100).padStart(2, "0")}`;
}
