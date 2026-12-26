import type { GstNumber } from "./gst-registration.ts";

export const registrationDescription =
  "The company's own GST number and its letter of undertaking (LUT) for each financial year. They decide which GST its invoices carry.";

export const registrationUnavailable = "The GST registration is not available.";

export const numberMissing = "The company's GST number is not entered yet.";

export const numberMissingEffect = "Until it is entered, the ERP cannot tell which GST an invoice carries.";

export const numberSaved = "The company's GST number is saved.";

export const lettersOfFormerNumber =
  "The LUTs on this page stay when the number changes. Change or delete each one that was given for the old number.";

export function numberActionLabel(number: GstNumber | undefined): string {
  return number === undefined ? "Enter the GST number" : "Change the GST number";
}

export function stateText({ stateCode, stateName }: Pick<GstNumber, "stateCode" | "stateName">): string {
  return stateName === undefined ? `Code ${stateCode}` : `${stateName} (${stateCode})`;
}
