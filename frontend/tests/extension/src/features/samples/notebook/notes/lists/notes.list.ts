import { defineList } from "@/shared/lists/list-definition";

export const noteNameMaxLength = 100;

export const notesList = defineList({
  pageSizes: [10, 20, 50, 100],
  defaultPageSize: 20,
  sortFields: ["name"],
  defaultSort: { field: "name", direction: "asc" },
  filters: [
    { kind: "text", param: "name", field: "name", operator: "contains", maxLength: noteNameMaxLength },
  ],
  columns: ["name"],
  hideableColumns: [],
});
