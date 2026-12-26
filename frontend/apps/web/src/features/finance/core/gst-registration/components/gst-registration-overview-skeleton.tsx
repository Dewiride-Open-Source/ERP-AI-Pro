import { LoadingStatus } from "@dewiride/erp-ui/components/feedback/loading-status";
import { Card, CardContent, CardHeader } from "@dewiride/erp-ui/components/ui/card";
import { Skeleton } from "@dewiride/erp-ui/components/ui/skeleton";

import { gstRegistrationNavigation } from "../../nav";

const cardPlaceholders = ["number", "letters"];

export function GstRegistrationOverviewSkeleton() {
  return (
    <LoadingStatus
      label="Loading the GST registration"
      pageTitle={gstRegistrationNavigation.title}
      className="grid gap-section"
      data-testid="gst-registration-loading"
    >
      <header className="grid gap-2">
        <div className="grid gap-2">
          <Skeleton className="h-3 w-full max-w-20" />
          <Skeleton className="h-9 w-full max-w-64" />
        </div>
        <Skeleton className="h-4 w-full max-w-prose" />
        <Skeleton className="h-4 w-full max-w-md" />
      </header>
      {cardPlaceholders.map((placeholder) => (
        <Card key={placeholder}>
          <CardHeader className="gap-2">
            <Skeleton className="h-5 w-full max-w-48" />
            <Skeleton className="h-4 w-full max-w-md" />
          </CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2">
            <Skeleton className="h-19 w-full" />
            <Skeleton className="h-19 w-full" />
          </CardContent>
        </Card>
      ))}
    </LoadingStatus>
  );
}
