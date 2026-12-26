import type { Metadata } from "next";

import { GstRegistrationOverview, gstRegistrationNavigation } from "@/features/finance/core";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(gstRegistrationNavigation.title, gstRegistrationNavigation.permission);
}

export default function GstRegistrationPage() {
  return (
    <RequirePermission permission={gstRegistrationNavigation.permission}>
      <GstRegistrationOverview />
    </RequirePermission>
  );
}
