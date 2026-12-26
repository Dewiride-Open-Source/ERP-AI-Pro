"use client";

import type { AttachmentResponse } from "@dewiride/erp-api-client";
import { Progress } from "@dewiride/erp-ui/components/ui/progress";
import { FileDropZone, type FileRejection } from "@dewiride/erp-ui/components/upload/file-drop-zone";
import { CheckCircle2Icon, CircleAlertIcon } from "lucide-react";
import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { ApiError, apiErrorMessage } from "@/shared/api/problem-details";
import { uploadFile } from "@/shared/api/upload";

import { limitsText, rejectionMessage, type UploadLimits } from "./upload-text";

type UploadState =
  | { readonly kind: "idle" }
  | { readonly kind: "uploading"; readonly fileName: string; readonly percent: number }
  | { readonly kind: "uploaded"; readonly fileName: string }
  | { readonly kind: "failed"; readonly fileName: string; readonly message: string };

export function UploadPanel({ path, limits }: { path: `/${string}`; limits: UploadLimits }) {
  const { maxSizeBytes, contentTypes } = limits;
  const router = useRouter();
  const [state, setState] = useState<UploadState>({ kind: "idle" });
  const [, startTransition] = useTransition();

  const upload = async (file: File) => {
    setState({ kind: "uploading", fileName: file.name, percent: 0 });
    try {
      await uploadFile<AttachmentResponse>(path, file, ({ loaded, total }) =>
        setState({ kind: "uploading", fileName: file.name, percent: Math.round((loaded / total) * 100) }),
      );
      setState({ kind: "uploaded", fileName: file.name });
      startTransition(() => router.refresh());
    } catch (error) {
      const message = error instanceof ApiError ? apiErrorMessage(error) : "The upload failed.";
      setState({ kind: "failed", fileName: file.name, message });
    }
  };

  const reject = (file: File, reason: FileRejection) =>
    setState({ kind: "failed", fileName: file.name, message: rejectionMessage(reason, maxSizeBytes) });

  return (
    <div className="grid gap-4">
      <FileDropZone
        accept={contentTypes}
        maxSizeBytes={maxSizeBytes}
        label="Drop a file here or choose one"
        hint={limitsText(limits)}
        disabled={state.kind === "uploading"}
        onFileAccepted={(file) => void upload(file)}
        onFileRejected={reject}
      />
      <div data-testid="upload-status" data-state={state.kind} className="grid min-h-6 gap-2">
        <div aria-live="polite">
          <StatusMessage state={state} />
        </div>
        {state.kind === "uploading" ? (
          <UploadProgress fileName={state.fileName} percent={state.percent} />
        ) : null}
      </div>
    </div>
  );
}

function StatusMessage({ state }: { state: UploadState }) {
  switch (state.kind) {
    case "idle":
      return null;
    case "uploading":
      return (
        <p className="text-sm wrap-anywhere">
          Uploading <span className="font-medium">{state.fileName}</span>…
        </p>
      );
    case "uploaded":
      return (
        <p className="flex items-center gap-2 text-sm">
          <CheckCircle2Icon className="size-4 shrink-0 text-primary" aria-hidden />
          <span className="min-w-0 wrap-anywhere">
            <span className="font-medium">{state.fileName}</span> was uploaded.
          </span>
        </p>
      );
    case "failed":
      return (
        <p className="flex items-center gap-2 text-sm text-destructive" data-testid="upload-error">
          <CircleAlertIcon className="size-4 shrink-0" aria-hidden />
          <span className="min-w-0 wrap-anywhere">
            <span className="font-medium">{state.fileName}</span>: {state.message}
          </span>
        </p>
      );
  }
}

function UploadProgress({ fileName, percent }: { fileName: string; percent: number }) {
  return (
    <div className="flex items-center gap-3">
      <Progress
        value={percent}
        aria-label={`Uploading ${fileName}`}
        className="flex-1"
        data-testid="upload-progress"
      />
      <span className="w-10 text-right text-sm text-muted-foreground tabular-nums" aria-hidden>
        {percent}%
      </span>
    </div>
  );
}
