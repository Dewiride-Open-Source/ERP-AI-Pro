import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { mayShow } from "@/shared/auth/permissions";
import { pageMetadata } from "@/shared/auth/require-permission";
import { requireSession } from "@/shared/auth/session";

import { engagementTitle } from "../../engagements/components/engagement-text";
import { getEngagement } from "../../engagements/server/queries";
import { clientsNavigation } from "../../nav";

// The title is the name of the contract, read through the same cached request as the page; no contract is read for a person without
// access, and an unknown one answers the page's not-found.
export async function engagementPageTitle(clientId: string, engagementId: string): Promise<Metadata> {
  const { permission } = clientsNavigation;
  if (!mayShow(await requireSession(), permission)) return pageMetadata(engagementTitle, permission);
  const read = await getEngagement(clientId, engagementId);
  if (read.status === "missing") notFound();
  return pageMetadata(
    read.status === "read" ? read.engagement.name || engagementTitle : engagementTitle,
    permission,
  );
}
