import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

const contactPlaceholders = ["first", "second"];

export function ClientContactsSkeleton() {
  return (
    <LoadingStatus label="Loading the contact people" data-testid="client-contacts-loading">
      <Card>
        <CardHeader className="gap-2">
          <Skeleton className="h-5 w-36" />
          <Skeleton className="h-4 w-full max-w-md" />
        </CardHeader>
        <CardContent className="grid gap-3 xl:grid-cols-2">
          {contactPlaceholders.map((placeholder) => (
            <Skeleton key={placeholder} className="h-32 w-full" />
          ))}
        </CardContent>
      </Card>
    </LoadingStatus>
  );
}
