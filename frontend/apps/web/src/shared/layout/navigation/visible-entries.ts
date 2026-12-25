import { mayShow } from "../../auth/permissions.ts";
import type { HeldSession } from "../../auth/session.ts";
import { isFeatureEnabled, type FeatureFlags } from "../../feature-flags/feature-flags.ts";
import type { NavigationEntry } from "../navigation-entry.ts";

export function visibleEntries<TEntry extends Partial<Pick<NavigationEntry, "featureFlag" | "permission">>>(
  entries: readonly TEntry[],
  flags: FeatureFlags,
  session: HeldSession,
): readonly TEntry[] {
  return entries.filter(
    ({ featureFlag, permission }) =>
      (featureFlag === undefined || isFeatureEnabled(flags, featureFlag)) &&
      (permission === undefined || mayShow(session, permission)),
  );
}
