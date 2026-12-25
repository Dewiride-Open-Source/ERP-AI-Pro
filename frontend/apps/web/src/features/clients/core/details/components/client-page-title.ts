import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { mayShow } from "@/shared/auth/permissions";
import { pageMetadata } from "@/shared/auth/require-permission";
import { requireSession } from "@/shared/auth/session";

import { clientsNavigation } from "../../nav";
import { getClient } from "../server/queries";

export const clientTitle = "Client";

// The title is the client's name, read through the same cached request as the page, so it is ready when the page is; a client
// is never read for a person without access, and an unknown one answers the page's not-found.
export async function clientPageTitle(clientId: string): Promise<Metadata> {
  const { permission } = clientsNavigation;
  if (!mayShow(await requireSession(), permission)) return pageMetadata(clientTitle, permission);
  const read = await getClient(clientId);
  if (read.status === "missing") notFound();
  return pageMetadata(
    read.status === "read" ? read.client.legalName || clientTitle : clientTitle,
    permission,
  );
}
