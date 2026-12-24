import type { EmailDeliveryResponse } from "@dewiride/erp-api-client";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { MailsIcon } from "lucide-react";
import { redirect, unstable_rethrow } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";
import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";
import { listApiParameters } from "@/shared/lists/list-api";
import { listHref, readListQuery, withPage, type SearchParameters } from "@/shared/lists/list-query";

import { emailNavigation } from "../../nav";
import { LaterRefreshesProvider } from "../hooks/use-later-refreshes";
import { emailsList } from "../lists/emails.list";
import { getEmailDelivery, getEmails } from "../server/queries";

import { DeliveryCard, type DeliveryRead } from "./delivery-card";
import { deliveryDetails, emailRows } from "./email-rows";
import { EmailsList } from "./emails-list";

const emailsHeadingId = "emails-heading";

export async function EmailsOverview({ searchParameters }: { searchParameters: SearchParameters }) {
  const { basePath, area, title } = emailNavigation;
  const { query, canonical } = readListQuery(searchParameters, emailsList);
  if (!canonical) redirect(listHref(basePath, query, emailsList));

  const session = await requireSession();
  const maySend = mayShow(session, "platform.email.messages.send");

  const [delivery, emails] = await Promise.allSettled([
    getEmailDelivery(),
    getEmails(listApiParameters(query, emailsList)),
  ]);
  for (const result of [delivery, emails]) {
    if (result.status === "rejected") unstable_rethrow(result.reason);
  }
  if (emails.status === "fulfilled") {
    const totalPages = emails.value.totalPages ?? 0;
    if (query.page > 1 && query.page > totalPages) {
      redirect(listHref(basePath, withPage(query, Math.max(1, totalPages)), emailsList));
    }
  }

  return (
    <div className="grid gap-section">
      <header>
        <p className="text-eyebrow text-primary uppercase">{area.title}</p>
        <h1 className="text-title">{title}</h1>
      </header>

      <LaterRefreshesProvider>
        <DeliveryCard read={deliveryRead(delivery)} maySend={maySend} />

        <Card data-testid="emails-card">
          <CardHeader>
            <CardTitle>
              <h2 id={emailsHeadingId} tabIndex={-1} className="flex items-center gap-2 outline-none">
                <MailsIcon className="size-4 text-muted-foreground" aria-hidden />
                All emails
              </h2>
            </CardTitle>
            <CardDescription>
              The newest first, unless you sort them otherwise. The page shows who an email goes to and its
              subject, never what it says. Times are in India Standard Time.
            </CardDescription>
          </CardHeader>
          <CardContent>
            {emails.status === "fulfilled" ? (
              <EmailsList
                query={query}
                page={{
                  page: emails.value.page ?? query.page,
                  pageSize: emails.value.pageSize ?? query.pageSize,
                  totalCount: emails.value.totalCount ?? 0,
                  pageCount: emails.value.totalPages ?? 0,
                }}
                emails={emailRows(emails.value.items ?? [])}
                maySend={maySend}
                labelledBy={emailsHeadingId}
              />
            ) : (
              <div
                role="status"
                data-testid="emails-unavailable"
                className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
              >
                <p className="font-medium">The emails are not available.</p>
                <p className="mt-1 text-sm text-muted-foreground">{describeFailure(emails.reason)}</p>
              </div>
            )}
          </CardContent>
        </Card>
      </LaterRefreshesProvider>
    </div>
  );
}

function deliveryRead(delivery: PromiseSettledResult<EmailDeliveryResponse>): DeliveryRead {
  if (delivery.status === "rejected") return { status: "failed", reason: describeFailure(delivery.reason) };
  const details = deliveryDetails(delivery.value);
  return details === undefined
    ? { status: "failed", reason: "The API's answer could not be read." }
    : { status: "read", details };
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}
