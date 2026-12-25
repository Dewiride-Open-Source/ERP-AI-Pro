import assert from "node:assert/strict";
import { test } from "node:test";

import { ApiError } from "@/shared/api/problem-details";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { mobileNumberMalformed, phoneNumberMaxLength } from "@/shared/forms/schemas/contact-details";

import {
  defaultRegisterPersonValues,
  displayNameMaxLength,
  employeeCodeMalformed,
  employeeCodeMaxLength,
  recordVersionSchema,
  registerPersonProblemMessages,
  registerPersonSchema,
  type RegisterPersonValues,
} from "./register-person.schema.ts";

const complete: RegisterPersonValues = {
  displayName: "  Meera Nair ",
  workEmail: " Meera.Nair@Example.com ",
  employeeCode: " DW-0042 ",
  phoneNumber: "98765 43210",
  dateOfJoining: "2026-04-01",
  roles: ["finance", "manager"],
};

function reported(values: unknown): string[] {
  const result = registerPersonSchema.safeParse(values);
  return result.success
    ? []
    : result.error.issues.map((issue) => `${issue.path.join(".")}: ${issue.message}`);
}

test("registerPersonSchema_DefaultValues_AsksForTheNameAndTheWorkEmailOnly", () => {
  assert.deepEqual(reported(defaultRegisterPersonValues), [
    "displayName: Enter the person's name.",
    "workEmail: Enter their work email.",
  ]);
});

test("registerPersonSchema_CompleteValues_ParsesTheTrimmedPersonWithALowerCaseEmail", () => {
  assert.deepEqual(registerPersonSchema.parse(complete), {
    displayName: "Meera Nair",
    workEmail: "meera.nair@example.com",
    employeeCode: "DW-0042",
    phoneNumber: "98765 43210",
    dateOfJoining: "2026-04-01",
    roles: ["finance", "manager"],
  });
});

test("registerPersonSchema_OptionalFieldsLeftEmpty_AreAbsent", () => {
  const parsed = registerPersonSchema.parse({
    ...complete,
    employeeCode: " ",
    phoneNumber: "",
    dateOfJoining: "",
    roles: [],
  });

  assert.equal(parsed.employeeCode, undefined);
  assert.equal(parsed.phoneNumber, undefined);
  assert.equal(parsed.dateOfJoining, undefined);
  assert.deepEqual(parsed.roles, []);
});

const refusals: readonly {
  readonly change: Partial<Record<keyof RegisterPersonValues, unknown>>;
  readonly expected: string;
}[] = [
  {
    change: { displayName: "M".repeat(displayNameMaxLength + 1) },
    expected: `displayName: Use ${displayNameMaxLength} characters or fewer.`,
  },
  {
    change: { workEmail: "meera.nair" },
    expected: "workEmail: Enter a work email such as name@example.com.",
  },
  {
    change: { employeeCode: "D".repeat(employeeCodeMaxLength + 1) },
    expected: `employeeCode: Use ${employeeCodeMaxLength} characters or fewer.`,
  },
  { change: { employeeCode: "-0042" }, expected: `employeeCode: ${employeeCodeMalformed}` },
  { change: { employeeCode: "DW 0042" }, expected: `employeeCode: ${employeeCodeMalformed}` },
  { change: { phoneNumber: "12345" }, expected: `phoneNumber: ${mobileNumberMalformed}` },
  {
    change: { phoneNumber: "9".repeat(phoneNumberMaxLength + 1) },
    expected: `phoneNumber: Use ${phoneNumberMaxLength} characters or fewer.`,
  },
  {
    change: { dateOfJoining: "31-02-2026" },
    expected: "dateOfJoining: Enter a real date as day-month-year, for example 31-03-2026.",
  },
  { change: { roles: ["administrator"] }, expected: "roles.0: Choose roles from the list." },
];

test("registerPersonSchema_OneFieldRefused_ReportsOnlyThatField", () => {
  for (const { change, expected } of refusals) {
    assert.deepEqual(reported({ ...complete, ...change }), [expected], JSON.stringify(change));
  }
});

test("registerPersonProblemMessages_RefusalsOfTheApi_AreWordedForThePerson", () => {
  assert.deepEqual(registerPersonProblemMessages, {
    "user.work-email-taken": "A person with this work email is already registered.",
    "user.employee-code-taken": "Another person already has this employee code.",
    "concurrency.conflict":
      "Someone registered a person with this work email or employee code at the same moment. Check People, then try again.",
  });
});

test("registerPersonProblemMessages_TwoRegistrationsOfOneEmailAtOnce_ShowThePlainSentenceNotTheApisDetail", () => {
  const raced = new ApiError({
    status: 409,
    code: "concurrency.conflict",
    detail: "User, ChangeRecord duplicates a row saved since it was read; reload and try again.",
    traceId: "0af7651916cd43dd8448eb211c80319c",
  });

  assert.deepEqual(problemToFormState(raced, { messages: registerPersonProblemMessages }), {
    status: "failed",
    message:
      "Someone registered a person with this work email or employee code at the same moment. Check People, then try again.",
    code: "concurrency.conflict",
    reference: "0af7651916cd43dd8448eb211c80319c",
  });
});

test("recordVersionSchema_MissingOrOverlongVersion_AsksForAReload", () => {
  for (const version of ["", "A".repeat(65), undefined]) {
    const result = recordVersionSchema.safeParse(version);
    assert.equal(result.success, false, String(version));
    assert.equal(
      result.error?.issues[0]?.message,
      "This page is out of date. Reload the page, then send the form again.",
    );
  }
  assert.equal(recordVersionSchema.parse("AAAAAAAAB9E="), "AAAAAAAAB9E=");
});
