import { DataTableSkeleton } from "@dewiride/erp-ui/components/data-table/data-table-skeleton";
import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

export function EmailsOverviewSkeleton() {
  return (
    <LoadingStatus
      label="Loading the emails"
      pageTitle="Emails"
      className="grid gap-section"
      data-testid="emails-loading"
    >
      <header className="grid gap-2">
        <Skeleton className="h-3 w-20" />
        <Skeleton className="h-9 w-full max-w-40" />
      </header>

      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-full max-w-44" />
          <Skeleton className="h-4 w-full max-w-md" />
        </CardHeader>
        <CardContent className="grid gap-4">
          <div className="grid gap-1">
            <Skeleton className="h-3 w-16" />
            <Skeleton className="h-4 w-full max-w-40" />
            <Skeleton className="h-4 w-full max-w-52" />
          </div>
          <Skeleton className="h-7 w-full max-w-44" />
        </CardContent>
      </Card>

      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-24" />
          <Skeleton className="h-4 w-full max-w-md" />
        </CardHeader>
        <CardContent>
          <DataTableSkeleton columns={5} />
        </CardContent>
      </Card>
    </LoadingStatus>
  );
}
