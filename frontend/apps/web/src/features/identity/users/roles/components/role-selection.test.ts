import assert from "node:assert/strict";
import { test } from "node:test";

import { orderedRoles } from "./role-selection.ts";

test("orderedRoles_RolesInAnyOrder_ListsThemAsTheErpDoes", () => {
  assert.deepEqual(orderedRoles(["manager", "finance"]), ["finance", "manager"]);
  assert.deepEqual(orderedRoles([]), []);
});
