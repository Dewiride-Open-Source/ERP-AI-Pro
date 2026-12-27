import assert from "node:assert/strict";
import { test } from "node:test";

import { newClientValues } from "../../entry/forms/client.schema.ts";

import {
  importClientsSchema,
  maxImportedClients,
  type ImportedClientValues,
} from "./client-import.schema.ts";

const client: ImportedClientValues = {
  ...newClientValues,
  gstin: "27abcde1234f1z5",
  legalName: "Sahyadri Traders",
  addressLine1: "12 Station Road",
  city: "Pune",
  postalCode: "411001",
};

function issuesOf(clients: unknown): (readonly [string, string])[] {
  const { error } = importClientsSchema.safeParse({ clients });
  return (error?.issues ?? []).map((issue) => [issue.path.join("."), issue.message]);
}

test("importClientsSchema_ClientsWithAndWithoutADeduction_AreReadLikeOnesOfTheForm", () => {
  const { data } = importClientsSchema.safeParse({
    clients: [client, { ...client, taxDeduction: "contractWork" }],
  });

  assert.deepEqual(
    data?.clients.map(({ gstin, paymentDays, taxDeduction }) => [gstin, paymentDays, taxDeduction]),
    [
      ["27ABCDE1234F1Z5", 30, undefined],
      ["27ABCDE1234F1Z5", 30, "contractWork"],
    ],
  );
});

test("importClientsSchema_RowThatBreaksARule_IsNamedByItsPlaceAndBox", () => {
  assert.deepEqual(issuesOf([client, { ...client, city: " " }]), [["clients.1.city", "Enter the city."]]);
  assert.deepEqual(
    issuesOf([{ ...client, taxDeduction: "rent" }]).map(([path]) => path),
    ["clients.0.taxDeduction"],
  );
});

test("importClientsSchema_NoClientOrMoreThanAFileHolds_IsRefused", () => {
  assert.deepEqual(issuesOf([]), [["clients", "Choose a file that holds at least one client."]]);
  assert.deepEqual(issuesOf(Array.from({ length: maxImportedClients + 1 }, () => client)), [
    ["clients", "An import takes at most 500 clients."],
  ]);
});
