"use server";

import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";

import { refusedOutcome } from "../../details/components/person-action-text";
import { displayNameMaxLength } from "../../registration/forms/register-person.schema";
import type { PersonSearch } from "../hooks/use-person-search";

import { searchColleagues } from "./queries";

export async function findColleagues(text: string): Promise<PersonSearch> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "identity.users.org-chart.read")) return { error: formMessages.forbidden };
  const parsed = z.string().safeParse(text);
  if (!parsed.success) return { error: formMessages.pageOutOfDate };
  if (parsed.data.trim().length > displayNameMaxLength) return { options: [] };

  try {
    return { options: await searchColleagues(parsed.data) };
  } catch (error) {
    unstable_rethrow(error);
    return { error: refusedOutcome(problemToFormState(error)).message };
  }
}
