import type { Metadata } from "next";

import { NewClient, newClientTitle } from "@/features/clients/core";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(newClientTitle, "clients.core.clients.create");
}

export default function NewClientPage() {
  return (
    <RequirePermission permission="clients.core.clients.create">
      <NewClient />
    </RequirePermission>
  );
}
