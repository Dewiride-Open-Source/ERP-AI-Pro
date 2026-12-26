"use client";

import { Badge } from "@dewiride/erp-ui/components/ui/badge";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { PencilIcon, PlusIcon } from "lucide-react";
import { useCallback, useState, type ReactNode } from "react";
import { toast } from "sonner";

import { useSavingDialog } from "@/shared/forms/client/use-saving-dialog";

import {
  ClientActionButton,
  ClientActionRefusalMessage,
} from "../../details/components/client-action-controls";
import type { ClientActionRefusal } from "../../details/components/client-action-text";

import { ContactDialog, type ContactDialogTarget } from "./contact-dialog";
import { changeLabel, contactForLabel, contactForTexts, type ContactRecord } from "./contact-text";
import { DeleteContactAction } from "./delete-contact-action";

const addButtonId = "client-contacts-add";

function changeButtonId(contactId: string): string {
  return `contact-${contactId}-change`;
}

export function ContactsPanel({
  clientId,
  contacts,
  canChange,
  headingId,
}: {
  clientId: string;
  contacts: readonly ContactRecord[];
  canChange: boolean;
  headingId: string;
}) {
  const { open, saving, setOpen, setSaving, onOpenChange } = useSavingDialog();
  const [target, setTarget] = useState<ContactDialogTarget>();
  const [opening, setOpening] = useState(0);

  const show = (next: ContactDialogTarget) => {
    setTarget(next);
    setOpening((count) => count + 1);
    setOpen(true);
  };
  const saved = useCallback(
    (message: string) => {
      setOpen(false);
      toast.success(message);
    },
    [setOpen],
  );

  return (
    <div className="grid min-w-0 gap-4" data-testid="contacts-panel">
      {canChange ? (
        <ClientActionButton
          id={addButtonId}
          pending={false}
          icon={PlusIcon}
          size="sm"
          aria-haspopup="dialog"
          className="w-fit"
          data-testid="contacts-add"
          onClick={() => show({ kind: "add", returnFocusTo: addButtonId })}
        >
          Add a contact
        </ClientActionButton>
      ) : null}

      {contacts.length === 0 ? (
        <Empty className="border" data-testid="contacts-empty">
          <EmptyHeader>
            <EmptyTitle>No contact people are recorded yet.</EmptyTitle>
            {canChange ? <EmptyDescription>Add the first one with Add a contact.</EmptyDescription> : null}
          </EmptyHeader>
        </Empty>
      ) : (
        <ul role="list" aria-labelledby={headingId} className="grid min-w-0 gap-3 xl:grid-cols-2">
          {contacts.map((contact) => (
            <ContactItem
              key={contact.id}
              clientId={clientId}
              contact={contact}
              canChange={canChange}
              headingId={headingId}
              onChange={show}
            />
          ))}
        </ul>
      )}

      {canChange ? (
        <ContactDialog
          clientId={clientId}
          target={target}
          opening={opening}
          open={open}
          saving={saving}
          onOpenChange={onOpenChange}
          onSaved={saved}
          onSavingChange={setSaving}
          fallbackFocusId={headingId}
        />
      ) : null}
    </div>
  );
}

function ContactItem({
  clientId,
  contact,
  canChange,
  headingId,
  onChange,
}: {
  clientId: string;
  contact: ContactRecord;
  canChange: boolean;
  headingId: string;
  onChange: (target: ContactDialogTarget) => void;
}) {
  const [refusal, setRefusal] = useState<ClientActionRefusal>();
  const { id, name, jobTitle, workEmail, phoneNumber, version } = contact;

  return (
    <li className="grid min-w-0 content-start gap-3 rounded-lg border bg-card p-4" data-testid="contact">
      <div className="flex min-w-0 items-start gap-2">
        <div className="min-w-0 flex-1">
          <p className="text-base font-medium wrap-anywhere" data-testid="contact-name">
            {name}
          </p>
          {jobTitle === undefined ? null : (
            <p className="wrap-anywhere text-muted-foreground" data-testid="contact-job-title">
              {jobTitle}
            </p>
          )}
        </div>
        {canChange ? (
          <div className="flex shrink-0 items-center gap-1">
            {version === undefined ? null : (
              <ClientActionButton
                id={changeButtonId(id)}
                pending={false}
                icon={PencilIcon}
                variant="ghost"
                size="sm"
                aria-label={changeLabel(name)}
                aria-haspopup="dialog"
                data-testid="contact-change"
                onClick={() =>
                  onChange({
                    kind: "change",
                    contact: { ...contact, version },
                    returnFocusTo: changeButtonId(id),
                  })
                }
              >
                <span className="max-sm:sr-only">Change</span>
              </ClientActionButton>
            )}
            <DeleteContactAction
              clientId={clientId}
              contactId={id}
              name={name}
              focusAfterDeleteId={headingId}
              onRefusal={setRefusal}
            />
          </div>
        ) : null}
      </div>

      <ul
        role="list"
        aria-label={contactForLabel}
        className="flex flex-wrap gap-1.5"
        data-testid="contact-for"
      >
        {contactForTexts(contact.contactFor).map((text) => (
          <li key={text}>
            <Badge variant="secondary">{text}</Badge>
          </li>
        ))}
      </ul>

      <dl className="flex min-w-0 flex-wrap gap-x-8 gap-y-3">
        {workEmail === undefined ? null : <Detail label="Work email">{workEmail}</Detail>}
        {phoneNumber === undefined ? null : <Detail label="Phone number">{phoneNumber}</Detail>}
      </dl>

      {refusal === undefined ? null : (
        <ClientActionRefusalMessage refusal={refusal} testId="contact-delete-error" />
      )}
    </li>
  );
}

function Detail({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-0.5 font-medium wrap-anywhere">{children}</dd>
    </div>
  );
}
