import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { mayShow } from "@/shared/auth/permissions";
import { pageMetadata } from "@/shared/auth/require-permission";
import { requireSession } from "@/shared/auth/session";

import { getClient } from "../../details/server/queries";

const editPermission = "clients.core.clients.change";

export const editClientTitle = "Edit a client";

export async function editClientPageTitle(clientId: string): Promise<Metadata> {
  if (!mayShow(await requireSession(), editPermission)) return pageMetadata(editClientTitle, editPermission);
  const read = await getClient(clientId);
  if (read.status === "missing") notFound();
  const name = read.status === "read" ? read.client.legalName : undefined;
  return pageMetadata(name ? `Edit ${name}` : editClientTitle, editPermission);
}
