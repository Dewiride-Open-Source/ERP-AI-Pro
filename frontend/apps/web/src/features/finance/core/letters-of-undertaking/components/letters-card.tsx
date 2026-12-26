import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { FileSignatureIcon } from "lucide-react";

import type { GstRegistration } from "../../gst-registration/components/gst-registration";

import { lettersDescription, lettersNeedNumber } from "./letter-text";
import { LettersPanel } from "./letters-panel";

const headingId = "letters-of-undertaking-heading";

export function LettersCard({
  registration: { number, currentYear, letters },
  canChange,
}: {
  registration: GstRegistration;
  canChange: boolean;
}) {
  return (
    <Card data-testid="letters-card">
      <CardHeader>
        <CardTitle>
          <h2 id={headingId} tabIndex={-1} className="flex items-center gap-2 outline-none">
            <FileSignatureIcon className="size-4 text-muted-foreground" aria-hidden />
            Letters of undertaking (LUT)
          </h2>
        </CardTitle>
        <CardDescription>{lettersDescription}</CardDescription>
      </CardHeader>
      <CardContent className="min-w-0">
        {number === undefined ? (
          <p className="text-sm text-muted-foreground" data-testid="letters-need-number">
            {lettersNeedNumber}
          </p>
        ) : (
          <LettersPanel
            letters={letters}
            currentYear={currentYear}
            canChange={canChange}
            headingId={headingId}
          />
        )}
      </CardContent>
    </Card>
  );
}
