import assert from "node:assert/strict";
import { test } from "node:test";

import { apiDateOf } from "@/shared/api/dates/date-only";
import { searchByCodeOrName } from "@/shared/lists/searched/searched-list-view";

import { engagementRows, engagementSearchKeys, type EngagementRow } from "./engagement-rows.ts";

const id = "0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b";

const row: EngagementRow = {
  id,
  name: "Website rebuild",
  billing: "Milestones",
  amount: "₹8,00,000.00 in all",
  dates: "01-04-2026 to 31-03-2027",
  state: "running",
  responsible: "Asha Rao",
};

test("engagementRows_AContract_HoldsWhatTheListShows", () => {
  assert.deepEqual(
    engagementRows([
      {
        id,
        name: "Website rebuild",
        billing: "milestones",
        amount: 800000,
        currency: "INR",
        startsOn: apiDateOf("2026-04-01"),
        endsOn: apiDateOf("2027-03-31"),
        state: "running",
        responsibleName: "Asha Rao",
      },
    ]),
    [row],
  );
});

test("engagementRows_APersonWhoLeftTheErp_IsSaidToHaveLeft", () => {
  const [shown] = engagementRows([
    {
      id,
      name: "Support",
      billing: "timeWorked",
      currency: "INR",
      startsOn: apiDateOf("2026-04-01"),
      responsibleName: null,
    },
  ]);

  assert.equal(shown?.responsible, "Somebody no longer in the ERP");
  assert.equal(shown?.amount, "By its rates");
  assert.equal(shown?.dates, "From 01-04-2026");
});

test("engagementRows_AContractWithoutAnIdOrName_IsLeftOut", () => {
  assert.deepEqual(engagementRows([{ id }, { name: "Support" }]), []);
});

test("engagementSearchKeys_ASearch_FindsTheContractByItsNameAndByThePersonResponsible", () => {
  const other = { ...row, id: "other", name: "Support", responsible: "Vikram Nair" };
  const found = (search: string) =>
    searchByCodeOrName([row, other], search, engagementSearchKeys).map(({ name }) => name);

  assert.deepEqual(found("rebuild web"), ["Website rebuild"]);
  assert.deepEqual(found("vikram"), ["Support"]);
});
