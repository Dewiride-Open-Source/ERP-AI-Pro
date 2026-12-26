import type { ContactResponse } from "@dewiride/erp-api-client";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { ContactRoundIcon } from "lucide-react";
import { unstable_rethrow } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";

import { listContacts } from "../server/queries";

import { contactRecords } from "./contact-text";
import { ContactsPanel } from "./contacts-panel";

const contactsHeadingId = "client-contacts-heading";

type ContactsRead =
  | { readonly status: "read"; readonly contacts: readonly ContactResponse[] }
  | { readonly status: "failed"; readonly reason: unknown };

export async function ClientContacts({ clientId, canChange }: { clientId: string; canChange: boolean }) {
  const read = await readContacts(clientId);

  return (
    <Card data-testid="client-contacts">
      <CardHeader>
        <CardTitle>
          <h2 id={contactsHeadingId} tabIndex={-1} className="flex items-center gap-2 outline-none">
            <ContactRoundIcon className="size-4 text-muted-foreground" aria-hidden />
            Contact people
          </h2>
        </CardTitle>
        <CardDescription>
          The people at this client and what each one is the contact for. Sorted by name.
        </CardDescription>
      </CardHeader>
      <CardContent>
        {read.status === "read" ? (
          <ContactsPanel
            clientId={clientId}
            contacts={contactRecords(read.contacts)}
            canChange={canChange}
            headingId={contactsHeadingId}
          />
        ) : (
          <Unavailable reason={describeFailure(read.reason)} />
        )}
      </CardContent>
    </Card>
  );
}

async function readContacts(clientId: string): Promise<ContactsRead> {
  try {
    return { status: "read", contacts: await listContacts(clientId) };
  } catch (error) {
    unstable_rethrow(error);
    return { status: "failed", reason: error };
  }
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}

function Unavailable({ reason }: { reason: string }) {
  return (
    <div
      role="status"
      data-testid="client-contacts-unavailable"
      className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
    >
      <p className="font-medium">The contact people are not available.</p>
      <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
    </div>
  );
}
