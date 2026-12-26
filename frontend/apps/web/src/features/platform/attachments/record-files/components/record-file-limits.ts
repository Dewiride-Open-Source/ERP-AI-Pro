import { unstable_rethrow } from "next/navigation";

import { mayShow } from "@/shared/auth/permissions";
import { requireSession } from "@/shared/auth/session";
import { isFeatureEnabled } from "@/shared/feature-flags/feature-flags";
import { getFeatureFlags } from "@/shared/feature-flags/queries";

import type { UploadLimits } from "../../files/components/upload-text";
import { getUploadPolicy } from "../../files/server/queries";
import { attachmentsNavigation } from "../../nav";

export async function mayUseRecordFiles(): Promise<boolean> {
  const [session, flags] = await Promise.all([requireSession(), getFeatureFlags()]);
  return (
    mayShow(session, "platform.attachments.record-files.use") &&
    isFeatureEnabled(flags, attachmentsNavigation.featureFlag)
  );
}

// For the form of a record that does not exist yet and takes its files along; undefined when it cannot take any, and the page
// of the saved record then offers them or says why not.
export async function readRecordFileLimits(): Promise<UploadLimits | undefined> {
  if (!(await mayUseRecordFiles())) return undefined;
  try {
    return await getUploadPolicy();
  } catch (error) {
    unstable_rethrow(error);
    return undefined;
  }
}
