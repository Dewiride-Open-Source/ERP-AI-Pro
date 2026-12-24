"use server";

import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { callApi } from "@/shared/api/client";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";

import {
  emailOutOfDate,
  emailSentAgain,
  refusedOutcome,
  sendAgainProblemMessages,
  testEmailProblemMessages,
  testEmailSent,
  type EmailActionOutcome,
} from "../components/email-text";

const emailId = z.uuid();

export async function sendTestEmail(): Promise<EmailActionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "platform.email.messages.send"))
    return { done: false, message: formMessages.forbidden };

  let address: string;
  try {
    const email = await callApi((client) =>
      client.api.platform.email.messages.tests.post({
        headers: { "Idempotency-Key": crypto.randomUUID() },
      }),
    );
    address = email.recipients?.[0]?.address ?? "";
  } catch (error) {
    unstable_rethrow(error);
    return refusedOutcome(problemToFormState(error, { messages: testEmailProblemMessages }));
  }
  refresh();
  return { done: true, message: testEmailSent(address) };
}

export async function sendEmailAgain(id: string): Promise<EmailActionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "platform.email.messages.send"))
    return { done: false, message: formMessages.forbidden };
  const parsed = emailId.safeParse(id);
  if (!parsed.success) return { done: false, message: emailOutOfDate };

  try {
    await callApi((client) => client.api.platform.email.messages.byId(parsed.data).sendAgain.post());
  } catch (error) {
    unstable_rethrow(error);
    return refusedOutcome(problemToFormState(error, { messages: sendAgainProblemMessages }));
  }
  refresh();
  return { done: true, message: emailSentAgain };
}
