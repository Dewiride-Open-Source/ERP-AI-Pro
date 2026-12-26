export const lettersDescription =
  "With an LUT for the financial year, invoices to SEZ units and to clients outside India go without GST. The company gives one on the GST portal for each year.";

export const lettersNeedNumber = "An LUT belongs to a GST number, and the company's is not entered yet.";

export const noLetters = "No LUT is entered yet.";

export const alreadyDeleted = "It had already been deleted.";

export interface DeletionQuestion {
  readonly title: string;
  readonly description: string;
  readonly confirm: string;
  readonly cancel: string;
  readonly done: string;
  readonly gone: string;
}

export function missingThisYearText(year: string): string {
  return `There is no LUT for ${year}, the current financial year. Until it is entered, invoices to SEZ units and to clients outside India carry IGST.`;
}

export function changeLetterLabel(year: string): string {
  return `Change the LUT for ${year}`;
}

export function deleteLetterLabel(year: string): string {
  return `Delete the LUT for ${year}`;
}

export function letterAdded(year: string): string {
  return `Added the LUT for ${year}.`;
}

export function letterChanged(year: string): string {
  return `Changed the LUT for ${year}.`;
}

export function letterDeletion(year: string): DeletionQuestion {
  return {
    title: `Delete the LUT for ${year}?`,
    description: `Without it, invoices of ${year} to SEZ units and to clients outside India carry IGST.`,
    confirm: "Delete",
    cancel: "Keep the LUT",
    done: `Deleted the LUT for ${year}.`,
    gone: `The LUT for ${year} is not in the list any more.`,
  };
}
