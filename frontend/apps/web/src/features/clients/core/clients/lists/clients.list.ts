import type { ClientKind, ClientStatus } from "@dewiride/erp-api-client";

import { defineList } from "@/shared/lists/list-definition";

export const clientKinds = [
  "registered",
  "unregistered",
  "specialEconomicZone",
  "overseas",
] as const satisfies readonly ClientKind[];

export const clientStatuses = ["active", "inactive"] as const satisfies readonly ClientStatus[];

export const clientSearchMaxLength = 100;

export const clientsList = defineList({
  pageSizes: [10, 20, 50, 100],
  defaultPageSize: 20,
  sortFields: ["legalName", "kind", "gstin", "paymentDays", "status"],
  defaultSort: { field: "legalName", direction: "asc" },
  filters: [
    {
      kind: "text",
      param: "search",
      field: "text",
      operator: "contains",
      maxLength: clientSearchMaxLength,
    },
    { kind: "options", param: "kind", field: "kind", values: clientKinds },
    { kind: "options", param: "status", field: "status", values: clientStatuses },
  ],
  columns: ["legalName", "kind", "gstin", "place", "paymentDays", "status"],
  hideableColumns: ["kind", "gstin", "place", "paymentDays", "status"],
});
