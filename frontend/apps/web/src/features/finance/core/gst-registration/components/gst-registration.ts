import type { GstRegistrationResponse, LetterOfUndertakingResponse } from "@dewiride/erp-api-client";

export interface GstNumber {
  readonly gstin: string;
  readonly stateCode: string;
  readonly stateName: string | undefined;
  readonly version: string;
}

export interface LetterOfUndertaking {
  readonly financialYear: string;
  readonly number: string;
  readonly version: string;
}

export interface GstRegistration {
  readonly number: GstNumber | undefined;
  readonly currentYear: string;
  readonly letters: readonly LetterOfUndertaking[];
}

export class UnreadableAnswerError extends TypeError {
  override readonly name = "UnreadableAnswerError";
}

// The API's contract names every member of a letter as present, and the members of the number as present together, so an answer
// without one cannot be shown faithfully, and the page reports the registration as unreadable rather than show part of it.
export function gstRegistrationOf(response: GstRegistrationResponse): GstRegistration {
  return {
    number: response.gstin ? numberOf(response) : undefined,
    currentYear: given(response.currentFinancialYear, "current financial year"),
    letters: (response.lettersOfUndertaking ?? []).map(letterOf),
  };
}

function numberOf(response: GstRegistrationResponse): GstNumber {
  return {
    gstin: given(response.gstin, "GST number"),
    stateCode: given(response.stateCode, "State code"),
    stateName: response.stateName ?? undefined,
    version: given(response.version, "version"),
  };
}

function letterOf(letter: LetterOfUndertakingResponse): LetterOfUndertaking {
  return {
    financialYear: given(letter.financialYear, "financial year of an LUT"),
    number: given(letter.number, "number of an LUT"),
    version: given(letter.version, "version of an LUT"),
  };
}

function given(value: string | null | undefined, member: string): string {
  if (!value) throw new UnreadableAnswerError(`The API answered the GST registration without its ${member}.`);
  return value;
}
