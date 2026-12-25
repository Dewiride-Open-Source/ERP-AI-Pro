import type { ReactNode } from "react";

import { notesNavigation } from "@/features/samples/notebook";
import { requireFeature } from "@/shared/feature-flags/require-feature";

export default async function NotebookLayout({ children }: Readonly<{ children: ReactNode }>) {
  await requireFeature(notesNavigation.featureFlag);
  return children;
}
