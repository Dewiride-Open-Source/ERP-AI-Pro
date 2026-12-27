import { z } from "zod";

import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";

import { clientSchemas } from "../../entry/forms/client.schema.ts";
import { taxDeductions } from "../../taxes/forms/tax-deduction.schema.ts";

export const maxImportedClients = 500;

const { boxes, withGstin, withoutGstin, abroad } = clientSchemas;

const choice = { taxDeduction: z.enum(taxDeductions).optional() };

export const importedClientSchema = boxes
  .extend(choice)
  .pipe(
    z.discriminatedUnion("kind", [
      withGstin.extend(choice),
      withoutGstin.extend(choice),
      abroad.extend(choice),
    ]),
  );

export const importClientsSchema = z.object({
  clients: z
    .array(importedClientSchema)
    .min(1, { error: "Choose a file that holds at least one client." })
    .max(maxImportedClients, { error: `An import takes at most ${maxImportedClients} clients.` }),
});

export type ImportedClientValues = z.input<typeof importedClientSchema>;

export type ImportedClientDetails = z.output<typeof importedClientSchema>;

export type ImportClientsValues = z.input<typeof importClientsSchema>;

export const importClientsProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Another client is being saved right now, so no client of the file was added. Try again in a moment.",
};
