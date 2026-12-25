import { DataTableSkeleton } from "@dewiride/erp-ui/components/data-table/data-table-skeleton";
import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

import { clientsNavigation } from "../../nav";

export function ClientsOverviewSkeleton() {
  return (
    <LoadingStatus
      label="Loading clients"
      pageTitle={clientsNavigation.title}
      className="grid gap-section"
      data-testid="clients-loading"
    >
      <header className="flex flex-wrap items-end justify-between gap-4">
        <Skeleton className="h-9 w-36" />
        <Skeleton className="h-8 w-40" />
      </header>

      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-36" />
          <Skeleton className="h-4 w-full max-w-128" />
        </CardHeader>
        <CardContent>
          <DataTableSkeleton columns={6} />
        </CardContent>
      </Card>
    </LoadingStatus>
  );
}
