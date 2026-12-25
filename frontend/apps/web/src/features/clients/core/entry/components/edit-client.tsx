import { notFound } from "next/navigation";

import { ReferenceListsProvider } from "@/features/platform/reference-data";
import { ApiError } from "@/shared/api/problem-details";

import { getClient } from "../../details/server/queries";
import { clientsNavigation } from "../../nav";
import { changeClientValues } from "../forms/client.schema";

import { EditClientForm } from "./edit-client-form";
import { editClientTitle } from "./edit-client-page-title";

const headingId = "edit-client-heading";

export async function EditClient({ clientId }: { clientId: string }) {
  const read = await getClient(clientId);
  if (read.status === "missing") notFound();
  if (read.status === "failed") return <EditUnavailable reason={describeFailure(read.reason)} />;

  const { client } = read;
  const name = client.legalName || "this client";

  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
        <h1 id={headingId} className="text-title wrap-anywhere">
          Edit {name}
        </h1>
      </header>

      <ReferenceListsProvider needs={{ countries: true, indianStates: true, currencies: true }}>
        <EditClientForm
          labelledBy={headingId}
          clientName={name}
          defaultValues={changeClientValues({ ...client, id: client.id ?? clientId })}
        />
      </ReferenceListsProvider>
    </div>
  );
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}

function EditUnavailable({ reason }: { reason: string }) {
  return (
    <div className="grid gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
        <h1 className="text-title">{editClientTitle}</h1>
      </header>
      <div
        role="status"
        data-testid="edit-client-unavailable"
        className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
      >
        <p className="font-medium">This client&apos;s details are not available.</p>
        <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
      </div>
    </div>
  );
}
