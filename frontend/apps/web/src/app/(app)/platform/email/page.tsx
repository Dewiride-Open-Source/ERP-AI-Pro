import type { Metadata } from "next";

import { emailNavigation, EmailsOverview } from "@/features/platform/email";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(emailNavigation.title, emailNavigation.permission);
}

export default async function EmailsPage({ searchParams }: Readonly<PageProps<"/platform/email">>) {
  return (
    <RequirePermission permission={emailNavigation.permission}>
      <EmailsOverview searchParameters={await searchParams} />
    </RequirePermission>
  );
}
