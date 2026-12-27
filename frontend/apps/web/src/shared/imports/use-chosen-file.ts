"use client";

import type { FileRejection } from "@dewiride/erp-ui/components/upload/file-drop-zone";
import { useRef, useState, useTransition } from "react";

import type { ImportedFile } from "./csv-file.ts";
import { readFileText } from "./file-text.ts";
import { fileRefusalText } from "./import-text.ts";

export type FileReading<T> = { readonly content: T } | { readonly refusal: string };

export type ChosenFile<T> =
  | { readonly status: "none" }
  | { readonly status: "reading"; readonly name: string }
  | { readonly status: "refused"; readonly message: string; readonly attempt: number }
  | { readonly status: "read"; readonly name: string; readonly content: T; readonly attempt: number };

export interface FileChoice<T> {
  readonly chosen: ChosenFile<T>;
  readonly locked: boolean;
  readonly take: (file: File) => void;
  readonly refuse: (file: File, rejection: FileRejection) => void;
  readonly lock: (locked: boolean) => void;
}

// A file chosen while an earlier one is still being read replaces it, so a late read is dropped; every refusal is a new
// alert, so a person who chooses the same wrong file again hears it again. The choice is locked while the rows of a file are
// being saved, because another file would take away the place where the answer is told.
export function useChosenFile<T>(
  imported: ImportedFile,
  read: (text: string, name: string) => FileReading<T> | Promise<FileReading<T>>,
): FileChoice<T> {
  const [chosen, setChosen] = useState<ChosenFile<T>>({ status: "none" });
  const [locked, lock] = useState(false);
  const [, startReading] = useTransition();
  const latest = useRef(0);

  const take = (file: File) => {
    latest.current += 1;
    const attempt = latest.current;
    const { name } = file;
    setChosen({ status: "reading", name });
    startReading(async () => {
      const text = await readFileText(name, () => file.arrayBuffer());
      const reading =
        "text" in text
          ? await read(text.text, name)
          : { refusal: fileRefusalText(name, text.refusal, imported) };
      if (attempt !== latest.current) return;
      setChosen(
        "content" in reading
          ? { status: "read", name, content: reading.content, attempt }
          : { status: "refused", message: reading.refusal, attempt },
      );
    });
  };

  const refuse = (file: File, rejection: FileRejection) => {
    latest.current += 1;
    const message = fileRefusalText(file.name, rejection, imported);
    setChosen({ status: "refused", message, attempt: latest.current });
  };

  return { chosen, locked, take, refuse, lock };
}
