import type { Metadata } from "next";

import { NotesOverview, notesNavigation } from "@/features/samples/notebook";
import { pageMetadata, RequirePermission } from "@/shared/auth/require-permission";

export function generateMetadata(): Promise<Metadata> {
  return pageMetadata(notesNavigation.title, notesNavigation.permission);
}

export default async function NotesPage({ searchParams }: Readonly<PageProps<"/samples/notebook/notes">>) {
  return (
    <RequirePermission permission={notesNavigation.permission}>
      <NotesOverview searchParameters={await searchParams} />
    </RequirePermission>
  );
}
