import { Card, CardContent, CardHeader, CardTitle } from "@dewiride/erp-ui/components/ui/card";
import { cn } from "@dewiride/erp-ui/lib/utils";
import type { LucideIcon } from "lucide-react";
import type { ReactNode } from "react";

const notGiven = "Not given";

// A card of two details stacks them, so an address or an email has the card's whole width.
export function DetailCard({
  title,
  icon: Icon,
  stacked = false,
  children,
}: {
  title: string;
  icon: LucideIcon;
  stacked?: boolean;
  children: ReactNode;
}) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>
          <h2 className="flex items-center gap-2">
            <Icon className="size-4 text-muted-foreground" aria-hidden />
            {title}
          </h2>
        </CardTitle>
      </CardHeader>
      <CardContent>
        <dl className={cn("grid gap-4", !stacked && "sm:grid-cols-2")}>{children}</dl>
      </CardContent>
    </Card>
  );
}

// A detail nobody entered reads "Not given".
export function Detail({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0 rounded-lg border bg-muted/40 p-4">
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 text-base font-medium wrap-anywhere">{children || notGiven}</dd>
    </div>
  );
}
