import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";

import { LettersCard } from "../../letters-of-undertaking/components/letters-card";
import { gstRegistrationNavigation } from "../../nav";
import { getGstRegistration } from "../server/queries";

import { GstNumberCard } from "./gst-number-card";
import { registrationDescription, registrationUnavailable } from "./gst-registration-text";

export async function GstRegistrationOverview() {
  const { title, area } = gstRegistrationNavigation;
  const [session, read] = await Promise.all([requireSession(), getGstRegistration()]);
  const canChange = mayShow(session, "finance.core.gst-registration.change");

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section" data-testid="gst-registration">
      <header className="grid gap-2">
        <div>
          <p className="text-eyebrow text-primary uppercase">{area.title}</p>
          <h1 className="text-title">{title}</h1>
        </div>
        <p className="max-w-prose text-body text-muted-foreground">{registrationDescription}</p>
      </header>

      {read.status === "read" ? (
        <>
          <GstNumberCard registration={read.registration} canChange={canChange} />
          <LettersCard registration={read.registration} canChange={canChange} />
        </>
      ) : (
        <div
          role="status"
          data-testid="gst-registration-unavailable"
          className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
        >
          <p className="font-medium">{registrationUnavailable}</p>
          <p className="mt-1 text-sm text-muted-foreground">{read.reason}</p>
        </div>
      )}
    </div>
  );
}
