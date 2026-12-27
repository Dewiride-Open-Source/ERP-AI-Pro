"use client";

import { Alert, AlertDescription, AlertTitle } from "@dewiride/erp-ui/components/ui/alert";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { TableBody, TableHead, TableHeader, TableRow } from "@dewiride/erp-ui/components/ui/table";
import { cn } from "@dewiride/erp-ui/lib/utils";
import { CircleAlertIcon, ListChecksIcon } from "lucide-react";
import { useId, type ReactNode } from "react";

import type { FileProblem } from "./csv-file";

export interface FileRowsColumn {
  readonly name: string;
  readonly numeric?: boolean | undefined;
}

export function fileCheckHeadingId(testId: string): string {
  return `${testId}-file-heading`;
}

export function FileCheck({ testId, name, children }: { testId: string; name: string; children: ReactNode }) {
  return (
    <Card data-testid={`${testId}-file`}>
      <CardHeader>
        <CardTitle>
          <h2 id={fileCheckHeadingId(testId)} className="flex items-center gap-2">
            <ListChecksIcon className="size-4 text-muted-foreground" aria-hidden />
            Check the file
          </h2>
        </CardTitle>
        <CardDescription className="wrap-anywhere">{name}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">{children}</CardContent>
    </Card>
  );
}

export function FileProblems({ testId, problems }: { testId: string; problems: readonly FileProblem[] }) {
  const titleId = useId();

  return (
    <Alert
      variant="destructive"
      role="group"
      aria-labelledby={titleId}
      data-testid={`${testId}-file-problems`}
    >
      <CircleAlertIcon aria-hidden />
      <AlertTitle>
        <h3 id={titleId}>Problems in the file</h3>
      </AlertTitle>
      <AlertDescription>
        <ul className="flex list-disc flex-col gap-1 pl-4">
          {problems.map((problem, index) => (
            <li key={`${index}-${problem.text}`} className="wrap-anywhere">
              {problem.text}
            </li>
          ))}
        </ul>
      </AlertDescription>
    </Alert>
  );
}

// A file holds hundreds of rows, so they scroll in a box of their own that the keyboard reaches, and what stands under them
// stays near. The box scrolls both ways, which the design system's Table leaves to a box of its own inside, so the names of
// the columns can stay in sight. The line a row is on stands first and takes no more room than its number, whatever the
// other columns need.
export function FileRows({
  testId,
  title,
  columns,
  children,
}: {
  testId: string;
  title: string;
  columns: readonly FileRowsColumn[];
  children: ReactNode;
}) {
  const titleId = useId();

  return (
    <div className="grid min-w-0 gap-2">
      <h3 id={titleId} className="font-medium">
        {title}
      </h3>
      <div
        role="region"
        aria-labelledby={titleId}
        tabIndex={0}
        className="max-h-96 overflow-auto rounded-lg border focus-ring"
        data-testid={testId}
      >
        <table data-slot="table" aria-labelledby={titleId} className="w-full caption-bottom text-sm">
          <TableHeader className="[&_tr]:border-b-0">
            <TableRow>
              {columns.map(({ name, numeric }, index) => (
                <TableHead
                  key={name}
                  className={cn(
                    "sticky top-0 bg-card shadow-[inset_0_-1px_0_var(--color-border)]",
                    numeric && "text-right",
                    index === 0 && "w-px",
                  )}
                >
                  {name}
                </TableHead>
              ))}
            </TableRow>
          </TableHeader>
          <TableBody>{children}</TableBody>
        </table>
      </div>
    </div>
  );
}
