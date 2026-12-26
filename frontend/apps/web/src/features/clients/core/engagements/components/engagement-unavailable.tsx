import { ApiError } from "@/shared/api/problem-details";

import { engagementsTitle } from "./engagement-text";

// A page about a contract whose data could not be read: the contract itself, or the client it is added for.
export function EngagementUnavailable({
  title,
  message,
  reason,
}: {
  title: string;
  message: string;
  reason: unknown;
}) {
  return (
    <div className="grid gap-section">
      <header className="grid gap-1">
        <p className="text-eyebrow text-primary uppercase">{engagementsTitle}</p>
        <h1 className="text-title">{title}</h1>
      </header>
      <div
        role="status"
        data-testid="engagement-unavailable"
        className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
      >
        <p className="font-medium">{message}</p>
        <p className="mt-1 text-sm text-muted-foreground">
          {reason instanceof ApiError ? reason.message : "The API did not respond."}
        </p>
      </div>
    </div>
  );
}
