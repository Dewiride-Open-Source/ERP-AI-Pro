import { ReferenceListsProvider } from "@/features/platform/reference-data";

import { clientsNavigation } from "../../nav";

import { NewClientForm } from "./new-client-form";

export const newClientTitle = "Add a client";

const headingId = "new-client-heading";

export function NewClient() {
  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
        <h1 id={headingId} className="text-title">
          {newClientTitle}
        </h1>
      </header>

      <ReferenceListsProvider needs={{ countries: true, indianStates: true, currencies: true }}>
        <NewClientForm labelledBy={headingId} />
      </ReferenceListsProvider>
    </div>
  );
}
