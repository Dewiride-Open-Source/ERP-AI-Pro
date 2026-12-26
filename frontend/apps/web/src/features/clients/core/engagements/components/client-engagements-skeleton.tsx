import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

const rowPlaceholders = ["first", "second", "third"];

export function ClientEngagementsSkeleton() {
  return (
    <LoadingStatus label="Loading the contracts" data-testid="client-engagements-loading">
      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-32" />
          <Skeleton className="h-4 w-full max-w-md" />
        </CardHeader>
        <CardContent className="grid gap-3">
          {rowPlaceholders.map((placeholder) => (
            <Skeleton key={placeholder} className="h-10 w-full" />
          ))}
        </CardContent>
      </Card>
    </LoadingStatus>
  );
}
