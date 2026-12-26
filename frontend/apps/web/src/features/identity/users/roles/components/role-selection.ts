import type { PersonRole } from "@dewiride/erp-api-client";

import { assignableRoles } from "../../registration/forms/register-person.schema.ts";

export function orderedRoles(roles: readonly PersonRole[]): readonly PersonRole[] {
  return assignableRoles.filter((role) => roles.includes(role));
}
