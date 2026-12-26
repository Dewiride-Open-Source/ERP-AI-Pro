import type { ContactPurpose, ContactResponse } from "@dewiride/erp-api-client";

import type { Choice } from "@/shared/forms/client/ticked-choices";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";

import { clientGone, type ActionQuestion } from "../../details/components/client-action-text.ts";
import { contactPurposes } from "../forms/contact.schema.ts";

export interface ContactRecord {
  readonly id: string;
  readonly name: string;
  readonly jobTitle: string | undefined;
  readonly contactFor: readonly ContactPurpose[];
  readonly workEmail: string | undefined;
  readonly phoneNumber: string | undefined;
  readonly version: string | undefined;
}

export const contactForLabel = "Contact for";

const generalContact = "General contact";

const purposeLabels: Readonly<Record<ContactPurpose, string>> = {
  invoices: "Invoices and payments",
  work: "The work itself",
  agreements: "Signing agreements",
};

export const purposeChoices: readonly Choice<ContactPurpose>[] = contactPurposes.map((purpose) => ({
  value: purpose,
  label: purposeLabels[purpose],
}));

export const contactAlreadyDeleted = "The contact had already been deleted.";

export const contactDeletionProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Someone else changed this contact at the same moment. Try again.",
  "client.not-found": clientGone,
};

export function contactRecords(contacts: readonly ContactResponse[]): ContactRecord[] {
  return contacts.flatMap((contact) =>
    contact.id && contact.name
      ? [
          {
            id: contact.id,
            name: contact.name,
            jobTitle: contact.jobTitle ?? undefined,
            contactFor: inOrder(contact.contactFor ?? []),
            workEmail: contact.workEmail ?? undefined,
            phoneNumber: contact.phoneNumber ?? undefined,
            version: contact.version ?? undefined,
          },
        ]
      : [],
  );
}

// What the list says a contact is for; one with nothing ticked is a general contact.
export function contactForTexts(purposes: readonly ContactPurpose[]): readonly string[] {
  return purposes.length === 0 ? [generalContact] : purposes.map((purpose) => purposeLabels[purpose]);
}

export function changeLabel(name: string): string {
  return `Change ${name}`;
}

export function deleteLabel(name: string): string {
  return `Delete ${name}`;
}

export function addedMessage(name: string): string {
  return `Added ${name}.`;
}

export function changedMessage(name: string): string {
  return `Saved ${name}.`;
}

export function contactDeletion(name: string): ActionQuestion {
  return {
    title: `Delete ${name}?`,
    description: `${name} leaves the contact people of this client for good.`,
    confirm: "Delete",
    cancel: "Keep the contact",
    done: `Deleted ${name}.`,
  };
}

function inOrder(purposes: readonly ContactPurpose[]): ContactPurpose[] {
  return contactPurposes.filter((purpose) => purposes.includes(purpose));
}
