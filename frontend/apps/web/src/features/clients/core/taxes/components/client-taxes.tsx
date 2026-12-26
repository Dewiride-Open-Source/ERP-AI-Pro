import type { ClientResponse } from "@dewiride/erp-api-client";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { PercentIcon } from "lucide-react";
import Link from "next/link";
import { unstable_rethrow } from "next/navigation";
import type { ReactNode } from "react";

import { gstRegistrationNavigation } from "@/features/finance/core";
import { ApiError } from "@/shared/api/problem-details";

import { placeOf } from "../../clients/components/client-rows";
import { readClientTaxes, readDeductionRates } from "../server/queries";

import { TaxDeductionDialog } from "./tax-deduction-dialog";
import {
  companyNumberMissing,
  deductionHint,
  deductionText,
  deductionTitle,
  gstReason,
  letterMissingText,
  limitsText,
  notChosen,
  taxesDescription,
  taxesUnavailable,
  treatmentLabel,
} from "./tax-text";
import {
  clientTaxesOf,
  type ClientTaxes as Taxes,
  type Deduction,
  type DeductionRates,
  type InvoiceGst,
} from "./taxes";

type TaxesRead =
  | { readonly status: "read"; readonly taxes: Taxes; readonly rates: DeductionRates }
  | { readonly status: "failed"; readonly reason: string };

export async function ClientTaxes({
  client,
  canChange,
  showsRegistration,
}: {
  client: ClientResponse & { id: string };
  canChange: boolean;
  showsRegistration: boolean;
}) {
  const read = await readTaxes(client.id, canChange && client.kind !== "overseas");

  return (
    <Card data-testid="client-taxes">
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <PercentIcon className="size-4 text-muted-foreground" aria-hidden />
            Taxes
          </h2>
        </CardTitle>
        <CardDescription>{taxesDescription}</CardDescription>
      </CardHeader>
      <CardContent>
        {read.status === "read" ? (
          <dl className="grid min-w-0 gap-4 lg:grid-cols-2">
            <GstOnInvoices client={client} gst={read.taxes.gst} showsRegistration={showsRegistration} />
            {client.kind === "overseas" ? null : (
              <HeldBack
                client={client}
                deduction={read.taxes.deduction}
                rates={read.rates}
                canChange={canChange}
              />
            )}
          </dl>
        ) : (
          <div
            role="status"
            data-testid="client-taxes-unavailable"
            className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
          >
            <p className="font-medium">{taxesUnavailable}</p>
            <p className="mt-1 text-sm text-muted-foreground">{read.reason}</p>
          </div>
        )}
      </CardContent>
    </Card>
  );
}

function GstOnInvoices({
  client,
  gst,
  showsRegistration,
}: {
  client: ClientResponse;
  gst: InvoiceGst | undefined;
  showsRegistration: boolean;
}) {
  return (
    <Tax label="GST on invoices" testId="client-gst">
      {gst === undefined || !client.kind ? (
        <p className="text-sm font-normal text-muted-foreground">{companyNumberMissing}</p>
      ) : (
        <>
          <p data-testid="client-gst-treatment">{treatmentLabel(gst.treatment)}</p>
          <p className="text-sm font-normal text-muted-foreground">
            {gstReason(client.kind, placeOf(client), gst)}
          </p>
          {gst.letterMissing ? (
            <p
              className="rounded-md bg-warning/10 px-3 py-2 text-sm font-normal text-warning dark:bg-warning/20"
              data-testid="client-gst-letter-missing"
            >
              {letterMissingText(gst.financialYear)}
            </p>
          ) : null}
        </>
      )}
      {showsRegistration ? (
        <p className="text-sm font-normal">
          <Link
            href={gstRegistrationNavigation.basePath}
            className="rounded-sm text-primary underline-offset-4 focus-ring hover:underline"
          >
            Open the company&apos;s GST registration
          </Link>
        </p>
      ) : null}
    </Tax>
  );
}

function HeldBack({
  client: { id, version },
  deduction,
  rates,
  canChange,
}: {
  client: ClientResponse & { id: string };
  deduction: Deduction | undefined;
  rates: DeductionRates;
  canChange: boolean;
}) {
  const limits = deduction === undefined ? undefined : limitsText(deduction.limits);

  return (
    <Tax label={deductionTitle} testId="client-deduction">
      <p data-testid="client-deduction-chosen">
        {deduction === undefined ? notChosen : deductionText(deduction)}
      </p>
      {deduction?.chosen === "nothing" ? (
        <p className="text-sm font-normal text-muted-foreground">{deductionHint("nothing", undefined)}</p>
      ) : null}
      {limits === undefined ? null : <p className="text-sm font-normal text-muted-foreground">{limits}</p>}
      {deduction?.provision === undefined ? null : (
        <p className="text-sm font-normal text-muted-foreground">{deduction.provision}</p>
      )}
      {canChange && version ? (
        <TaxDeductionDialog clientId={id} version={version} chosen={deduction?.chosen} rates={rates} />
      ) : null}
    </Tax>
  );
}

function Tax({ label, testId, children }: { label: string; testId: string; children: ReactNode }) {
  return (
    <div className="min-w-0 rounded-lg border bg-muted/40 p-4" data-testid={testId}>
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 grid min-w-0 gap-2 text-base font-medium wrap-anywhere">{children}</dd>
    </div>
  );
}

// The rates only explain the choices of the dialog, so the card shows without them when they cannot be read.
async function readTaxes(clientId: string, withRates: boolean): Promise<TaxesRead> {
  try {
    const [taxes, rates] = await Promise.all([
      readClientTaxes(clientId),
      withRates ? ratesOrNone() : Promise.resolve<DeductionRates>({}),
    ]);
    return { status: "read", taxes: clientTaxesOf(taxes), rates };
  } catch (error) {
    unstable_rethrow(error);
    return {
      status: "failed",
      reason: error instanceof ApiError ? error.message : "The API did not respond.",
    };
  }
}

async function ratesOrNone(): Promise<DeductionRates> {
  try {
    return await readDeductionRates();
  } catch (error) {
    unstable_rethrow(error);
    return {};
  }
}
