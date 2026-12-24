import { defineList } from "@/shared/lists/list-definition";

export const emailSubjectMaxLength = 255;

export const emailsList = defineList({
  pageSizes: [10, 20, 50, 100],
  defaultPageSize: 10,
  sortFields: ["queuedAt", "sentAt"],
  defaultSort: { field: "queuedAt", direction: "desc" },
  filters: [
    { kind: "text", param: "search", field: "text", operator: "contains", maxLength: emailSubjectMaxLength },
    { kind: "options", param: "sent", field: "sent", values: ["true", "false"] },
    { kind: "dateRange", param: "created", field: "queuedAt", instant: true },
  ],
  columns: ["subject", "recipients", "state", "queuedAt", "sentAt"],
  hideableColumns: ["queuedAt", "sentAt"],
});
