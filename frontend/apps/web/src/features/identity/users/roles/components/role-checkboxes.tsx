"use client";

import type { PersonRole } from "@dewiride/erp-api-client";
import type { ComponentProps } from "react";

import { CheckboxGroup } from "@/shared/forms/client/checkbox-group";

import { roleLabel } from "../../people/components/person-text";
import { assignableRoles } from "../../registration/forms/register-person.schema";

const roleChoices = assignableRoles.map((role) => ({ value: role, label: roleLabel(role) }));

export function RoleCheckboxes(props: Omit<ComponentProps<typeof CheckboxGroup<PersonRole>>, "choices">) {
  return <CheckboxGroup {...props} choices={roleChoices} />;
}
