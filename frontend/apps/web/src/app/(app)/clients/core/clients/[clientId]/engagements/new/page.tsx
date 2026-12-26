import type { Metadata } from "next";

import { NewEngagement, newEngagementTitle } from "@/features/clients/core";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(newEngagementTitle, "clients.core.clients.change");
}

export default async function NewEngagementPage({
  params,
}: Readonly<PageProps<"/clients/core/clients/[clientId]/engagements/new">>) {
  const { clientId } = await params;
  return (
    <RequirePermission permission="clients.core.clients.change">
      <NewEngagement clientId={clientId} />
    </RequirePermission>
  );
}
