import type { EngagementState } from "@dewiride/erp-api-client";
import { Badge } from "@dewiride/erp-ui/components/ui/badge";

import { stateLabel } from "./engagement-text";

export function EngagementStateBadge({
  state,
  testId,
}: {
  state: EngagementState;
  testId?: string | undefined;
}) {
  return state === "running" ? (
    <Badge
      variant="outline"
      className="border-transparent bg-success/10 text-success dark:bg-success/20"
      data-testid={testId}
    >
      {stateLabel(state)}
    </Badge>
  ) : (
    <Badge variant={state === "notStarted" ? "outline" : "secondary"} data-testid={testId}>
      {stateLabel(state)}
    </Badge>
  );
}
