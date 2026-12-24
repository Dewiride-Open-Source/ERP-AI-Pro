import type { ReactNode } from "react";

import { emailNavigation } from "@/features/platform/email";
import { requireFeature } from "@/shared/feature-flags/require-feature";

export default async function EmailLayout({ children }: Readonly<{ children: ReactNode }>) {
  await requireFeature(emailNavigation.featureFlag);
  return children;
}
