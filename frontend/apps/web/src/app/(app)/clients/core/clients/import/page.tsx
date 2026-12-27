import type { Metadata } from "next";

import { ImportClients, importClientsTitle } from "@/features/clients/core";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(importClientsTitle, "clients.core.clients.create");
}

export default function ImportClientsPage() {
  return (
    <RequirePermission permission="clients.core.clients.create">
      <ImportClients />
    </RequirePermission>
  );
}
