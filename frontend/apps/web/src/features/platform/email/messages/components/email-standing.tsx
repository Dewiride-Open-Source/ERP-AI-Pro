import { Badge } from "@dewiride/erp-ui/components/ui/badge";

import { stageDetail, stageLabel, type EmailProgress, type EmailStage } from "./email-text";

interface BadgeLook {
  readonly variant: "secondary" | "outline" | "destructive";
  readonly className?: string;
}

const looks: Readonly<Record<EmailStage, BadgeLook>> = {
  leaving: { variant: "secondary" },
  retrying: {
    variant: "outline",
    className: "border-transparent bg-warning/10 text-warning dark:bg-warning/20",
  },
  sent: {
    variant: "outline",
    className: "border-transparent bg-success/10 text-success dark:bg-success/20",
  },
  failed: { variant: "destructive" },
};

export function EmailStanding({
  email,
}: {
  email: EmailProgress & { readonly problem: string | undefined };
}) {
  const { variant, className } = looks[email.stage];
  const detail = stageDetail(email);

  return (
    <div className="flex flex-col items-start gap-1" data-testid="email-state">
      <span className="inline-flex flex-wrap items-center gap-x-2 gap-y-1">
        <Badge variant={variant} className={className}>
          {stageLabel(email.stage)}
        </Badge>
        {detail === undefined ? null : (
          <>
            {" "}
            <span className="text-sm text-muted-foreground">{detail}</span>
          </>
        )}
      </span>
      {email.problem === undefined ? null : <p className="text-sm wrap-anywhere">{email.problem}</p>}
    </div>
  );
}
