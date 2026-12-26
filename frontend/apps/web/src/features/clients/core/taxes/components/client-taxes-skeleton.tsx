import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

const taxPlaceholders = ["gst", "deduction"];

export function ClientTaxesSkeleton() {
  return (
    <LoadingStatus label="Loading the taxes" data-testid="client-taxes-loading">
      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-24" />
          <Skeleton className="h-4 w-full max-w-md" />
        </CardHeader>
        <CardContent className="grid gap-4 lg:grid-cols-2">
          {taxPlaceholders.map((placeholder) => (
            <Skeleton key={placeholder} className="h-32 w-full" />
          ))}
        </CardContent>
      </Card>
    </LoadingStatus>
  );
}
