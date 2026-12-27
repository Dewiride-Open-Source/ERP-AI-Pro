import { ReferenceListsProvider } from "@/features/platform/reference-data";

import { clientsNavigation } from "../../nav";

import { ImportClientsForm } from "./import-clients-form";

export const importClientsTitle = "Add clients from a file";

export function ImportClients() {
  return (
    <div className="grid min-w-0 grid-cols-1 gap-section">
      <header className="grid gap-2">
        <p className="text-eyebrow text-primary uppercase">{clientsNavigation.title}</p>
        <h1 className="text-title">{importClientsTitle}</h1>
        <p className="max-w-prose text-muted-foreground">
          Add many clients at once from a CSV file, saved from Excel or Google Sheets. The ERP shows what it
          will add before anything is saved, and adds all of them or none.
        </p>
      </header>

      <ReferenceListsProvider needs={{ countries: true, indianStates: true, currencies: true }}>
        <ImportClientsForm />
      </ReferenceListsProvider>
    </div>
  );
}
