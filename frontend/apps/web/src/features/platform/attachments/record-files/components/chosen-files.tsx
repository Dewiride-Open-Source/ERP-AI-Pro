"use client";

import { Button } from "@dewiride/erp-ui/components/ui/button";
import { FileDropZone, type FileRejection } from "@dewiride/erp-ui/components/upload/file-drop-zone";
import { keepFocus } from "@dewiride/erp-ui/lib/pointer/keep-focus";
import { CircleAlertIcon, FileTextIcon, XIcon } from "lucide-react";
import { useId, useRef, useState } from "react";

import { useFocusAfterDeletion } from "@/shared/feedback/use-focus-after-deletion";
import { formatBytes } from "@/shared/format/sizes";

import { limitsText, rejectionMessage, type UploadLimits } from "../../files/components/upload-text";

import { chosenCountText } from "./record-file-text";

export interface ChosenFile {
  readonly key: number;
  readonly file: File;
}

export interface ChosenFilesProps {
  readonly limits: UploadLimits;
  readonly files: readonly ChosenFile[];
  readonly onFilesChange: (files: readonly ChosenFile[]) => void;
  readonly saving: boolean;
}

// The files wait in the browser until the form around them has saved its record, because a file belongs to a record from the
// moment it is stored.
export function ChosenFiles({ limits, files, onFilesChange, saving }: ChosenFilesProps) {
  const countId = useId();
  const nextKey = useRef(0);
  const [refused, setRefused] = useState<string>();

  const add = (file: File) => {
    setRefused(undefined);
    nextKey.current += 1;
    onFilesChange([...files, { key: nextKey.current, file }]);
  };
  const refuse = (file: File, reason: FileRejection) =>
    setRefused(`${file.name}: ${rejectionMessage(reason, limits.maxSizeBytes)}`);

  return (
    <div className="grid min-w-0 gap-3" data-testid="chosen-files">
      <FileDropZone
        accept={limits.contentTypes}
        maxSizeBytes={limits.maxSizeBytes}
        label="Drop a file here or choose one"
        hint={limitsText(limits)}
        disabled={saving}
        onFileAccepted={add}
        onFileRejected={refuse}
      />
      {refused === undefined ? null : (
        <p
          role="alert"
          className="flex items-center gap-2 text-sm text-destructive"
          data-testid="chosen-files-error"
        >
          <CircleAlertIcon className="size-4 shrink-0" aria-hidden />
          <span className="min-w-0 wrap-anywhere">{refused}</span>
        </p>
      )}
      <p id={countId} tabIndex={-1} role="status" className="text-sm text-muted-foreground outline-none">
        {chosenCountText(files.length)}
      </p>
      {files.length === 0 ? null : (
        <ul role="list" aria-labelledby={countId} className="grid min-w-0 gap-2">
          {files.map((chosen) => (
            <ChosenFileItem
              key={chosen.key}
              file={chosen.file}
              saving={saving}
              focusAfterRemovalId={countId}
              onRemove={() => {
                setRefused(undefined);
                onFilesChange(files.filter((other) => other.key !== chosen.key));
              }}
            />
          ))}
        </ul>
      )}
    </div>
  );
}

function ChosenFileItem({
  file,
  saving,
  focusAfterRemovalId,
  onRemove,
}: {
  file: File;
  saving: boolean;
  focusAfterRemovalId: string;
  onRemove: () => void;
}) {
  const focusAfterRemoval = useFocusAfterDeletion(focusAfterRemovalId);

  return (
    <li
      className="flex min-w-0 items-center gap-3 rounded-lg border bg-card p-2 pl-3"
      data-testid="chosen-file"
    >
      <FileTextIcon className="size-4 shrink-0 text-muted-foreground" aria-hidden />
      <span className="min-w-0 flex-1">
        <span className="block font-medium wrap-anywhere">{file.name}</span>
        <span className="block text-sm text-muted-foreground">{formatBytes(file.size)}</span>
      </span>
      <Button
        type="button"
        variant="ghost"
        size="sm"
        disabled={saving}
        aria-label={`Remove ${file.name}`}
        data-testid="chosen-file-remove"
        onMouseDown={keepFocus}
        onClick={() => {
          focusAfterRemoval();
          onRemove();
        }}
      >
        <XIcon aria-hidden />
        <span className="max-sm:sr-only">Remove</span>
      </Button>
    </li>
  );
}
