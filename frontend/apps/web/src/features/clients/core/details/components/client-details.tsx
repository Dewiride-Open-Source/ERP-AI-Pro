import type { ClientResponse } from "@dewiride/erp-api-client";
import { Card, CardContent, CardHeader, CardTitle } from "@dewiride/erp-ui/components/ui/card";
import { cn } from "@dewiride/erp-ui/lib/utils";
import { Building2Icon, MailIcon, MapPinIcon, ReceiptIndianRupeeIcon, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";

import { placeOf } from "../../clients/components/client-rows";
import { kindLabel, paymentDueText } from "../../clients/components/client-text";

import { addressLines, currencyText } from "./client-detail-text";

const notGiven = "Not given";

// A detail the client's kind does not have, such as the GST number of a client outside India, is left out; one it has but
// nobody entered reads "Not given".
export function ClientDetails({ client }: { client: ClientResponse }) {
  const { kind, paymentDays } = client;
  const abroad = kind === "overseas";
  const hasGstin = kind === "registered" || kind === "specialEconomicZone";
  const lines = addressLines(client);

  return (
    <div className="grid min-w-0 gap-4 xl:grid-cols-2" data-testid="client-details">
      <DetailCard title="Who the client is" icon={Building2Icon}>
        <Detail label="Kind of client">{kind ? kindLabel(kind) : undefined}</Detail>
        {hasGstin ? (
          <Detail label="GST number">
            {client.gstin ? <span className="font-mono">{client.gstin}</span> : undefined}
          </Detail>
        ) : null}
        <Detail label="Legal name">{client.legalName}</Detail>
        <Detail label="Trade name">{client.tradeName}</Detail>
      </DetailCard>

      <DetailCard title="Address for invoices" icon={MapPinIcon} stacked>
        <Detail label="Address">
          {lines.length === 0
            ? undefined
            : lines.map((line, index) => (
                <span key={index} className="block">
                  {line}
                </span>
              ))}
        </Detail>
        <Detail label={abroad ? "Country" : "State"}>{placeOf(client)}</Detail>
      </DetailCard>

      <DetailCard title="Contact" icon={MailIcon} stacked>
        <Detail label="Email for invoices">{client.invoiceEmail}</Detail>
        <Detail label="Phone">{client.phoneNumber}</Detail>
      </DetailCard>

      <DetailCard title="Invoices and payment" icon={ReceiptIndianRupeeIcon}>
        <Detail label="Currency">{currencyText(client.currency)}</Detail>
        <Detail label="Payment due">
          {paymentDays === null || paymentDays === undefined ? undefined : paymentDueText(paymentDays)}
        </Detail>
        {abroad ? null : (
          <Detail label="TAN">
            {client.tan ? <span className="font-mono">{client.tan}</span> : undefined}
          </Detail>
        )}
      </DetailCard>
    </div>
  );
}

// A card of two details stacks them, so an address or an email has the card's whole width.
function DetailCard({
  title,
  icon: Icon,
  stacked = false,
  children,
}: {
  title: string;
  icon: LucideIcon;
  stacked?: boolean;
  children: ReactNode;
}) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <Icon className="size-4 text-muted-foreground" aria-hidden />
            {title}
          </h2>
        </CardTitle>
      </CardHeader>
      <CardContent>
        <dl className={cn("grid gap-4", !stacked && "sm:grid-cols-2")}>{children}</dl>
      </CardContent>
    </Card>
  );
}

function Detail({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0 rounded-lg border bg-muted/40 p-4">
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 text-base font-medium wrap-anywhere">{children || notGiven}</dd>
    </div>
  );
}
