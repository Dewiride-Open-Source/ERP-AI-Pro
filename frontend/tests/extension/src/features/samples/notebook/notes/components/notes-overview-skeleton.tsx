import { DataTableSkeleton } from "@dewiride/erp-ui/components/data-table/data-table-skeleton";
import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";

import { notesNavigation } from "../../nav";

export function NotesOverviewSkeleton() {
  return (
    <LoadingStatus label="Loading notes" pageTitle={notesNavigation.title} data-testid="notes-loading">
      <DataTableSkeleton columns={1} />
    </LoadingStatus>
  );
}
