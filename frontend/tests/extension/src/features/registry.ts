import { NotesLink, NotesLinkSkeleton, notesNavigation } from "@/features/samples/notebook";
import type { HeaderControl } from "@/shared/layout/header-control";
import type { NavigationEntry } from "@/shared/layout/navigation-entry";

import * as community from "../../../../apps/web/src/features/registry";

export const navigation: readonly NavigationEntry[] = [...community.navigation, notesNavigation];

export const headerControls: readonly HeaderControl[] = [
  {
    id: notesNavigation.id,
    featureFlag: notesNavigation.featureFlag,
    permission: notesNavigation.permission,
    control: NotesLink,
    skeleton: NotesLinkSkeleton,
  },
  ...community.headerControls,
];
