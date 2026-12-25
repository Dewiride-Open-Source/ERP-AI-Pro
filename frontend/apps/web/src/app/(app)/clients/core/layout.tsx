import type { ReactNode } from "react";

import { clientsNavigation } from "@/features/clients/core";
import { requireFeature } from "@/shared/feature-flags/require-feature";

export default async function CoreLayout({ children }: Readonly<{ children: ReactNode }>) {
  await requireFeature(clientsNavigation.featureFlag);
  return children;
}
