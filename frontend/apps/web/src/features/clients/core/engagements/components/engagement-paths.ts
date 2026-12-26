import type { FileRecord } from "@/features/platform/attachments";

import { clientPath } from "../../clients/components/client-paths";

export function newEngagementPath(clientId: string) {
  return `${clientPath(clientId)}/engagements/new` as const;
}

export function engagementPath(clientId: string, engagementId: string) {
  return `${clientPath(clientId)}/engagements/${engagementId}` as const;
}

export function editEngagementPath(clientId: string, engagementId: string) {
  return `${engagementPath(clientId, engagementId)}/edit` as const;
}

export function engagementFiles(engagementId: string): FileRecord {
  return { type: "clients.core.engagements", id: engagementId };
}
