import type { Metadata } from "next";

import { clientsNavigation, EngagementOverview, engagementPageTitle } from "@/features/clients/core";
import { RequirePermission } from "@/shared/auth/require-permission";

export async function generateMetadata({
  params,
}: PageProps<"/clients/core/clients/[clientId]/engagements/[engagementId]">): Promise<Metadata> {
  const { clientId, engagementId } = await params;
  return engagementPageTitle(clientId, engagementId);
}

export default async function EngagementPage({
  params,
}: Readonly<PageProps<"/clients/core/clients/[clientId]/engagements/[engagementId]">>) {
  const { clientId, engagementId } = await params;
  return (
    <RequirePermission permission={clientsNavigation.permission}>
      <EngagementOverview clientId={clientId} engagementId={engagementId} />
    </RequirePermission>
  );
}
