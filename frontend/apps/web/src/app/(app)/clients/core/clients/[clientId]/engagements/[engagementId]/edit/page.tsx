import type { Metadata } from "next";

import { EditEngagement, editEngagementPageTitle } from "@/features/clients/core";
import { RequirePermission } from "@/shared/auth/require-permission";

export async function generateMetadata({
  params,
}: PageProps<"/clients/core/clients/[clientId]/engagements/[engagementId]/edit">): Promise<Metadata> {
  const { clientId, engagementId } = await params;
  return editEngagementPageTitle(clientId, engagementId);
}

export default async function EditEngagementPage({
  params,
}: Readonly<PageProps<"/clients/core/clients/[clientId]/engagements/[engagementId]/edit">>) {
  const { clientId, engagementId } = await params;
  return (
    <RequirePermission permission="clients.core.clients.change">
      <EditEngagement clientId={clientId} engagementId={engagementId} />
    </RequirePermission>
  );
}
