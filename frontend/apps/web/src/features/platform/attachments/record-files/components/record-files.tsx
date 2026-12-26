import type { AttachmentResponse } from "@dewiride/erp-api-client";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@dewiride/erp-ui/components/ui/card";
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from "@dewiride/erp-ui/components/ui/empty";
import { PaperclipIcon } from "lucide-react";
import { unstable_rethrow } from "next/navigation";

import { ApiError } from "@/shared/api/problem-details";

import type { UploadLimits } from "../../files/components/upload-text";
import { UploadPanel } from "../../files/components/upload-panel";
import { getUploadPolicy } from "../../files/server/queries";
import { listRecordFiles } from "../server/queries";

import { RecordFileItem } from "./record-file-item";
import { mayUseRecordFiles } from "./record-file-limits";
import { recordFiles, recordFilesPath, type FileRecord } from "./record-file-text";

const headingId = "record-files-heading";

// The files of one record of another module, on the page of that record. The page says whether the person may change them; the
// API asks the record's module again for every file. Nothing shows while files are switched off or not for this person.
export async function RecordFiles({
  record,
  title,
  description,
  canChange,
}: {
  record: FileRecord;
  title: string;
  description: string;
  canChange: boolean;
}) {
  if (!(await mayUseRecordFiles())) return null;

  const [files, limits] = await Promise.allSettled([
    listRecordFiles(record.type, record.id),
    canChange ? getUploadPolicy() : undefined,
  ]);
  for (const result of [files, limits]) {
    if (result.status === "rejected") unstable_rethrow(result.reason);
  }

  return (
    <Card data-testid="record-files">
      <CardHeader>
        <CardTitle>
          <h2 id={headingId} tabIndex={-1} className="flex items-center gap-2 outline-none">
            <PaperclipIcon className="size-4 text-muted-foreground" aria-hidden />
            {title}
          </h2>
        </CardTitle>
        <CardDescription>{description}</CardDescription>
      </CardHeader>
      <CardContent className="grid min-w-0 gap-4">
        {canChange ? <Adding record={record} limits={limits} /> : null}
        {files.status === "fulfilled" ? (
          <FileList record={record} attachments={files.value} canChange={canChange} />
        ) : (
          <Unavailable title="The files are not available." reason={describeFailure(files.reason)} />
        )}
      </CardContent>
    </Card>
  );
}

function Adding({
  record,
  limits,
}: {
  record: FileRecord;
  limits: PromiseSettledResult<UploadLimits | undefined>;
}) {
  if (limits.status === "rejected") {
    return <Unavailable title="No file can be added right now." reason={describeFailure(limits.reason)} />;
  }
  return limits.value === undefined ? null : (
    <UploadPanel path={recordFilesPath(record)} limits={limits.value} />
  );
}

function FileList({
  record,
  attachments,
  canChange,
}: {
  record: FileRecord;
  attachments: readonly AttachmentResponse[];
  canChange: boolean;
}) {
  const files = recordFiles(attachments);
  if (files.length === 0) {
    return (
      <Empty className="border" data-testid="record-files-empty">
        <EmptyHeader>
          <EmptyTitle>No files are stored here yet.</EmptyTitle>
          {canChange ? <EmptyDescription>Add the first one above.</EmptyDescription> : null}
        </EmptyHeader>
      </Empty>
    );
  }

  return (
    <ul role="list" aria-labelledby={headingId} className="grid min-w-0 gap-3">
      {files.map((file) => (
        <RecordFileItem
          key={file.id}
          record={record}
          file={file}
          canChange={canChange}
          focusAfterDeleteId={headingId}
        />
      ))}
    </ul>
  );
}

function describeFailure(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : "The API did not respond.";
}

function Unavailable({ title, reason }: { title: string; reason: string }) {
  return (
    <div
      role="status"
      data-testid="record-files-unavailable"
      className="rounded-lg border border-destructive/40 bg-destructive/5 p-4"
    >
      <p className="font-medium">{title}</p>
      <p className="mt-1 text-sm text-muted-foreground">{reason}</p>
    </div>
  );
}
