import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { SendIcon } from "lucide-react";
import type { ReactNode } from "react";

import type { DeliveryDetails } from "./email-rows";
import { deliveryDescription } from "./email-text";
import { MailboxText } from "./mailbox-text";
import { SendTestEmail } from "./send-test-email";

export type DeliveryRead =
  | { readonly status: "read"; readonly details: DeliveryDetails }
  | { readonly status: "failed"; readonly reason: string };

export function DeliveryCard({ read, maySend }: { read: DeliveryRead; maySend: boolean }) {
  return (
    <Card data-testid="email-delivery-card">
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <SendIcon className="size-4 text-muted-foreground" aria-hidden />
            How emails are sent
          </h2>
        </CardTitle>
        {read.status === "read" ? (
          <CardDescription>{deliveryDescription(read.details.delivery)}</CardDescription>
        ) : null}
      </CardHeader>
      <DeliveryContent read={read} maySend={maySend} />
    </Card>
  );
}

function DeliveryContent({ read, maySend }: { read: DeliveryRead; maySend: boolean }) {
  if (read.status === "failed") {
    return (
      <CardContent>
        <div
          role="status"
          data-testid="email-delivery-unavailable"
          className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
        >
          <p className="font-medium">How emails are sent is not available.</p>
          <p className="mt-1 text-sm text-muted-foreground">{read.reason}</p>
        </div>
      </CardContent>
    );
  }

  const { delivery, sender, folder } = read.details;
  if (delivery === "none") return null;
  return (
    <CardContent className="grid gap-4">
      <dl className="grid items-start gap-x-6 gap-y-3 sm:grid-cols-2">
        {sender === undefined ? null : (
          <Detail label="Sender" testId="email-sender">
            <MailboxText mailbox={sender} />
          </Detail>
        )}
        {folder === undefined ? null : (
          <Detail label="Folder" testId="email-folder">
            <span className="font-mono text-sm break-all">{folder}</span>
          </Detail>
        )}
      </dl>
      {maySend ? <SendTestEmail /> : null}
    </CardContent>
  );
}

function Detail({ label, testId, children }: { label: string; testId: string; children: ReactNode }) {
  return (
    <div className="grid min-w-0 gap-0.5" data-testid={testId}>
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd className="min-w-0 wrap-anywhere">{children}</dd>
    </div>
  );
}
