import "server-only";

import { unstable_rethrow } from "next/navigation";
import { cache } from "react";

import { callApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";

import {
  gstRegistrationOf,
  UnreadableAnswerError,
  type GstRegistration,
} from "../components/gst-registration";

export type GstRegistrationRead =
  | { readonly status: "read"; readonly registration: GstRegistration }
  | { readonly status: "failed"; readonly reason: string };

export const getGstRegistration = cache(async (): Promise<GstRegistrationRead> => {
  try {
    const answer = await callApi((client) => client.api.finance.core.gstRegistration.get());
    return { status: "read", registration: gstRegistrationOf(answer) };
  } catch (error) {
    unstable_rethrow(error);
    return { status: "failed", reason: describeFailure(error) };
  }
});

function describeFailure(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof UnreadableAnswerError
    ? "The API's answer could not be read."
    : "The API did not respond.";
}
