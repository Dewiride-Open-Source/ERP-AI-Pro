import type { ClientResponse } from "@dewiride/erp-api-client";
import { Building2Icon, MailIcon, MapPinIcon, ReceiptIndianRupeeIcon } from "lucide-react";

import { placeOf } from "../../clients/components/client-rows";
import { kindLabel, paymentDueText } from "../../clients/components/client-text";

import { addressLines, currencyText } from "./client-detail-text";
import { Detail, DetailCard } from "./detail-card";

// A detail the client's kind does not have, such as the GST number of a client outside India, is left out.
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
