import type { ClientResponse } from "@dewiride/erp-api-client";

const rupees = "INR";

// The lines of the address as an envelope carries them, without the State or the country, which stand beside it.
export function addressLines({
  addressLine1,
  addressLine2,
  city,
  postalCode,
}: Pick<ClientResponse, "addressLine1" | "addressLine2" | "city" | "postalCode">): string[] {
  return [addressLine1, addressLine2, [city, postalCode].filter(Boolean).join(" ")].filter(
    (line): line is string => Boolean(line),
  );
}

export function currencyText(code: string | null | undefined): string | undefined {
  return code === rupees ? `Rupees (${rupees})` : (code ?? undefined);
}
