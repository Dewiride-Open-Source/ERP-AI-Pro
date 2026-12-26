import { unstable_rethrow } from "next/navigation";

import {
  keptDesignationOptions,
  withKeptDesignations,
  type KeptEntry,
  type OrganisationOption,
} from "../../organisation/components/organisation-options";
import { listDesignationOptions } from "../../organisation/server/queries";

export interface DesignationChoices {
  readonly options: readonly OrganisationOption[];
  readonly readable: boolean;
}

// The designations a form of another module offers, read on the server with its page, those its record names already
// included. When the list cannot be read the form still opens, with the record's own designations alone.
export async function readDesignationChoices(kept: readonly KeptEntry[] = []): Promise<DesignationChoices> {
  try {
    return { options: withKeptDesignations(await listDesignationOptions(), kept), readable: true };
  } catch (error) {
    unstable_rethrow(error);
    return { options: keptDesignationOptions(kept), readable: false };
  }
}
