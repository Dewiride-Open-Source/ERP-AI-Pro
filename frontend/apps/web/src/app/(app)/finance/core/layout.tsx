import type { ReactNode } from "react";

import { gstRegistrationNavigation } from "@/features/finance/core";
import { requireFeature } from "@/shared/feature-flags/require-feature";

export default async function CoreLayout({ children }: Readonly<{ children: ReactNode }>) {
  await requireFeature(gstRegistrationNavigation.featureFlag);
  return children;
}
