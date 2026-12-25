import type { PersonRole } from "@dewiride/erp-api-client";
import { z } from "zod";

import { formMessages } from "@/shared/forms/errors/form-messages";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import { optionalPhoneNumber } from "@/shared/forms/schemas/contact-details";
import { calendarDateSchema, optionalInput, requiredText } from "@/shared/forms/schemas/field-schemas";

export const displayNameMaxLength = 256;

export const workEmailMaxLength = 254;

export const employeeCodeMaxLength = 32;

export const recordVersionMaxLength = 64;

export const assignableRoles = ["finance", "hr", "manager"] as const satisfies readonly PersonRole[];

export const employeeCodeMalformed =
  "Use letters, digits, hyphens, slashes and underscores, starting with a letter or a digit.";

export const employeeCodeTaken = "Another person already has this employee code.";

export const personGone = "This person's record no longer exists.";

const nameMissing = "Enter the person's name.";

const workEmailMissing = "Enter their work email.";

const workEmailMalformed = "Enter a work email such as name@example.com.";

const roleUnknown = "Choose roles from the list.";

const employeeCodePattern = /^[A-Za-z0-9][A-Za-z0-9/_-]*$/;

export const employeeCodeSchema = optionalInput(
  z
    .string()
    .trim()
    .max(employeeCodeMaxLength, { error: `Use ${employeeCodeMaxLength} characters or fewer.`, abort: true })
    .regex(employeeCodePattern, { error: employeeCodeMalformed }),
);

export const phoneNumberSchema = optionalPhoneNumber({ landlines: false });

export const dateOfJoiningSchema = calendarDateSchema({ required: false });

export const rolesSchema = z
  .array(z.enum(assignableRoles, { error: roleUnknown }), { error: roleUnknown })
  .max(assignableRoles.length, { error: roleUnknown });

export const recordVersionSchema = z
  .string({ error: formMessages.pageOutOfDate })
  .min(1, { error: formMessages.pageOutOfDate })
  .max(recordVersionMaxLength, { error: formMessages.pageOutOfDate });

export const registerPersonSchema = z.object({
  displayName: requiredText(displayNameMaxLength, { required: nameMissing }),
  workEmail: requiredText(workEmailMaxLength, { required: workEmailMissing })
    .toLowerCase()
    .pipe(z.email({ error: workEmailMalformed })),
  employeeCode: employeeCodeSchema,
  phoneNumber: phoneNumberSchema,
  dateOfJoining: dateOfJoiningSchema,
  roles: rolesSchema,
});

export type RegisterPersonValues = z.input<typeof registerPersonSchema>;

export const defaultRegisterPersonValues: RegisterPersonValues = {
  displayName: "",
  workEmail: "",
  employeeCode: "",
  phoneNumber: "",
  dateOfJoining: "",
  roles: [],
};

export const registerPersonProblemMessages: ProblemMessages = {
  "user.work-email-taken": "A person with this work email is already registered.",
  "user.employee-code-taken": employeeCodeTaken,
  "concurrency.conflict":
    "Someone registered a person with this work email or employee code at the same moment. Check People, then try again.",
};
