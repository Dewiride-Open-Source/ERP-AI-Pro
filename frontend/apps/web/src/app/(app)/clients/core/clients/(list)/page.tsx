import type { Metadata } from "next";

import { ClientsOverview, clientsNavigation } from "@/features/clients/core";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(clientsNavigation.title, clientsNavigation.permission);
}

export default async function ClientsPage({ searchParams }: Readonly<PageProps<"/clients/core/clients">>) {
  return (
    <RequirePermission permission={clientsNavigation.permission}>
      <ClientsOverview searchParameters={await searchParams} />
    </RequirePermission>
  );
}
