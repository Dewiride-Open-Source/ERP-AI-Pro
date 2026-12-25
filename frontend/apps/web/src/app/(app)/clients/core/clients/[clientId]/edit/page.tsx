import type { Metadata } from "next";

import { EditClient, editClientPageTitle } from "@/features/clients/core";
import { RequirePermission } from "@/shared/auth/require-permission";

export async function generateMetadata({
  params,
}: PageProps<"/clients/core/clients/[clientId]/edit">): Promise<Metadata> {
  return editClientPageTitle((await params).clientId);
}

export default async function EditClientPage({
  params,
}: Readonly<PageProps<"/clients/core/clients/[clientId]/edit">>) {
  const { clientId } = await params;
  return (
    <RequirePermission permission="clients.core.clients.change">
      <EditClient clientId={clientId} />
    </RequirePermission>
  );
}
