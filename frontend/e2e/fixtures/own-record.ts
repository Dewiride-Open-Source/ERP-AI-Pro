import { expect } from "@playwright/test";

import type { SignedInApi } from "./test";

export const ownRecordHoldPath = "/api/__test/own-record/hold";

// The end-to-end API host keeps the person's own record, with the theme they saved, on its way to the page until the returned
// function lets it go, so a spec can use a page the record has not reached yet. The page finishes loading only then, so open it
// with `waitUntil: "commit"`, and leave WebKit out, which keeps the page's scripts back that long.
export async function holdOwnRecord(api: SignedInApi): Promise<() => Promise<void>> {
  const held = await api.put(ownRecordHoldPath);
  expect(held.status(), "holding the person's own record back").toBe(204);
  return async () => {
    const letGo = await api.delete(ownRecordHoldPath);
    expect(letGo.status(), "letting the person's own record go").toBe(204);
  };
}
