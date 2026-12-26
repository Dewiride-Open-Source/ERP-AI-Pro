import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { mayShow } from "@/shared/auth/permissions";
import { pageMetadata } from "@/shared/auth/require-permission";
import { requireSession } from "@/shared/auth/session";

import { getEngagement } from "../../engagements/server/queries";

const editPermission = "clients.core.clients.change";

export const editEngagementTitle = "Edit a contract";

export async function editEngagementPageTitle(clientId: string, engagementId: string): Promise<Metadata> {
  if (!mayShow(await requireSession(), editPermission)) {
    return pageMetadata(editEngagementTitle, editPermission);
  }
  const read = await getEngagement(clientId, engagementId);
  if (read.status === "missing") notFound();
  const name = read.status === "read" ? read.engagement.name : undefined;
  return pageMetadata(name ? `Edit ${name}` : editEngagementTitle, editPermission);
}
