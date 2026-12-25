import type { Metadata } from "next";

import { ClientOverview, clientsNavigation, clientPageTitle } from "@/features/clients/core";
import { RequirePermission } from "@/shared/auth/require-permission";

export async function generateMetadata({
  params,
}: PageProps<"/clients/core/clients/[clientId]">): Promise<Metadata> {
  return clientPageTitle((await params).clientId);
}

export default async function ClientPage({
  params,
}: Readonly<PageProps<"/clients/core/clients/[clientId]">>) {
  const { clientId } = await params;
  return (
    <RequirePermission permission={clientsNavigation.permission}>
      <ClientOverview clientId={clientId} />
    </RequirePermission>
  );
}
