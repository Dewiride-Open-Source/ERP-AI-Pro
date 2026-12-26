import { Card, CardContent, CardHeader, CardTitle } from "@dewiride/erp-ui/components/ui/card";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { LandmarkIcon } from "lucide-react";
import type { ReactNode } from "react";

import { GstNumberDialog } from "./gst-number-dialog";
import type { GstRegistration } from "./gst-registration";
import { numberMissing, numberMissingEffect, stateText } from "./gst-registration-text";

export function GstNumberCard({
  registration: { number, letters },
  canChange,
}: {
  registration: GstRegistration;
  canChange: boolean;
}) {
  return (
    <Card data-testid="gst-number-card">
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <LandmarkIcon className="size-4 text-muted-foreground" aria-hidden />
            GST number
          </h2>
        </CardTitle>
      </CardHeader>
      <CardContent className="grid min-w-0 gap-4">
        {number === undefined ? (
          <Empty className="border" data-testid="gst-number-missing">
            <EmptyHeader>
              <EmptyTitle>{numberMissing}</EmptyTitle>
              <EmptyDescription>{numberMissingEffect}</EmptyDescription>
            </EmptyHeader>
          </Empty>
        ) : (
          <dl className="grid min-w-0 gap-4 sm:grid-cols-2" data-testid="gst-number">
            <Detail label="GST number">
              <span className="font-mono">{number.gstin}</span>
            </Detail>
            <Detail label="State">{stateText(number)}</Detail>
          </dl>
        )}
        {canChange ? <GstNumberDialog number={number} hasLetters={letters.length > 0} /> : null}
      </CardContent>
    </Card>
  );
}

function Detail({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0 rounded-lg border bg-muted/40 p-4">
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 text-base font-medium wrap-anywhere">{children}</dd>
    </div>
  );
}
