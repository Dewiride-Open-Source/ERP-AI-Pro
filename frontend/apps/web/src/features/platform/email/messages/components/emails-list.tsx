"use client";

import type { DataTableColumn, DataTablePage } from "@dewiride/erp-ui/components/data-table/data-table";
import { DataTableDateRangeFilter } from "@dewiride/erp-ui/components/data-table/filters/date-range-filter";
import { DataTableOptionsFilter } from "@dewiride/erp-ui/components/data-table/filters/options-filter";
import { DataTableTextFilter } from "@dewiride/erp-ui/components/data-table/filters/text-filter";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { RotateCcwIcon } from "lucide-react";
import { useCallback, useMemo } from "react";

import { formatDateTimeIst } from "@/shared/format/dates";
import { isDateRange, type ListQuery } from "@/shared/lists/list-query";
import { ListTable } from "@/shared/lists/list-table";

import { emailNavigation } from "../../nav";
import { useEmailFocus } from "../hooks/use-email-focus";
import { useEmailNews } from "../hooks/use-email-news";
import { useLaterRefreshes } from "../hooks/use-later-refreshes";
import { useLeaveWithFocus } from "../hooks/use-leave-with-focus";
import { emailsList, emailSubjectMaxLength } from "../lists/emails.list";
import { sendEmailAgain } from "../server/actions";

import { EmailAction } from "./email-action";
import type { EmailRow } from "./email-rows";
import { EmailStanding } from "./email-standing";
import { aboutEmail, attachmentsText, notSent, sendAgainLabel, sentText } from "./email-text";
import { MailboxText } from "./mailbox-text";

const sentOptions = [
  { value: "true", label: "Sent" },
  { value: "false", label: notSent },
];

const missing = "—";

const noChoices: readonly string[] = [];

type EmailHandlers = {
  readonly onSent: () => void;
  readonly onLeave: (emailId: string) => void;
};

function emailColumns(
  maySend: boolean,
  { onSent, onLeave }: EmailHandlers,
): readonly DataTableColumn<EmailRow>[] {
  return [
    {
      id: "subject",
      header: "Subject",
      cell: (email) => <Subject email={email} onLeave={onLeave} />,
      hideable: false,
      role: "title",
      className: "min-w-32 max-w-80 whitespace-normal",
    },
    {
      id: "recipients",
      header: "To",
      cell: (email) => (
        <ul role="list" className="grid gap-1.5" data-testid="email-recipients">
          {email.recipients.map((recipient, index) => (
            <li key={index}>
              <MailboxText mailbox={recipient} />
            </li>
          ))}
        </ul>
      ),
      hideable: false,
      className: "min-w-32 max-w-72 whitespace-normal",
    },
    {
      id: "state",
      header: "State",
      cell: (email) => <EmailStanding email={email} />,
      hideable: false,
      className: "min-w-32 max-w-72 whitespace-normal",
    },
    {
      id: "queuedAt",
      header: "Created",
      cell: (email) => (email.queuedAt === undefined ? missing : formatDateTimeIst(email.queuedAt)),
      sort: "date",
    },
    { id: "sentAt", header: "Sent", cell: (email) => sentText(email.sentAt), sort: "date" },
    ...(maySend
      ? [
          {
            id: "actions",
            header: "Actions",
            role: "actions",
            align: "end",
            cell: (email) => <SendAgain email={email} onSent={onSent} onLeave={onLeave} />,
          } satisfies DataTableColumn<EmailRow>,
        ]
      : []),
  ];
}

export function EmailsList({
  query,
  page,
  emails,
  maySend,
  labelledBy,
}: {
  query: ListQuery;
  page: DataTablePage;
  emails: readonly EmailRow[];
  maySend: boolean;
  labelledBy: string;
}) {
  const onLeave = useEmailFocus(emails, labelledBy);
  const onSent = useLaterRefreshes();
  const news = useEmailNews(emails);
  const columns = useMemo(() => emailColumns(maySend, { onSent, onLeave }), [maySend, onSent, onLeave]);
  const { search, sent, created } = query.filters;

  return (
    <>
      <ListTable
        basePath={emailNavigation.basePath}
        definition={emailsList}
        query={query}
        page={page}
        label="Emails"
        labelledBy={labelledBy}
        noun={{ one: "email", other: "emails" }}
        columns={columns}
        rows={emails}
        getRowId={(email) => email.id}
        noMatches="No emails match these filters."
        empty={
          <Empty className="border" data-testid="emails-empty">
            <EmptyHeader>
              <EmptyTitle>No emails yet.</EmptyTitle>
              <EmptyDescription>Each email the ERP sends appears here.</EmptyDescription>
            </EmptyHeader>
          </Empty>
        }
        filters={
          <>
            <DataTableTextFilter
              name="search"
              label="Search"
              defaultValue={typeof search === "string" ? search : ""}
              placeholder="Subject, name or address"
              maxLength={emailSubjectMaxLength}
            />
            <DataTableOptionsFilter
              name="sent"
              label="Sent"
              options={sentOptions}
              defaultValues={Array.isArray(sent) ? sent : noChoices}
            />
            <DataTableDateRangeFilter
              name="created"
              label="Created between"
              defaultValue={created !== undefined && isDateRange(created) ? created : { from: "", to: "" }}
            />
          </>
        }
      />
      <p role="status" className="sr-only" data-testid="emails-news">
        {news}
      </p>
    </>
  );
}

function Subject({
  email: { id, subject, attachmentCount },
  onLeave,
}: { email: EmailRow } & Pick<EmailHandlers, "onLeave">) {
  const leave = useCallback(() => onLeave(id), [onLeave, id]);
  const subjectRef = useLeaveWithFocus<HTMLSpanElement>(leave);
  const attachments = attachmentsText(attachmentCount);

  return (
    <span className="grid gap-0.5">
      <span
        ref={subjectRef}
        tabIndex={-1}
        className="rounded-sm font-medium wrap-anywhere focus-ring"
        data-email-subject={id}
        data-testid="email-subject"
      >
        {subject}
      </span>
      {attachments === undefined ? null : (
        <span className="text-sm font-normal text-muted-foreground">{attachments}</span>
      )}
    </span>
  );
}

function SendAgain({ email, onSent, onLeave }: { email: EmailRow } & EmailHandlers) {
  const { id, stage } = email;
  const leave = useCallback(() => onLeave(id), [onLeave, id]);
  const label = sendAgainLabel(stage);
  if (label === undefined) return null;

  return (
    <EmailAction
      label={label}
      accessibleName={aboutEmail(label, email)}
      icon={RotateCcwIcon}
      send={() => sendEmailAgain(id)}
      onSent={onSent}
      onLeave={leave}
      align="end"
      testId="email-send-again"
    />
  );
}
