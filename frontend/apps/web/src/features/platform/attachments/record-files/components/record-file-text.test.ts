import assert from "node:assert/strict";
import { test } from "node:test";

import {
  chosenCountText,
  recordFiles,
  recordFilesPath,
  storedText,
  storingText,
} from "./record-file-text.ts";

test("recordFilesPath_Record_IsTheAddressOfItsFiles", () => {
  assert.equal(
    recordFilesPath({ type: "clients.core.engagements", id: "0193f0a1-0000-7000-8000-000000000001" }),
    "/platform/attachments/records/clients.core.engagements/0193f0a1-0000-7000-8000-000000000001/files",
  );
});

test("recordFiles_StoredFile_SaysItsTypeItsSizeAndWhenItWasAdded", () => {
  const [file] = recordFiles([
    {
      id: "f-1",
      fileName: "agreement.pdf",
      contentType: "application/pdf",
      sizeBytes: 1536,
      createdAt: new Date("2026-12-26T08:45:00Z"),
    },
  ]);

  assert.equal(file?.id, "f-1");
  assert.equal(file?.fileName, "agreement.pdf");
  assert.match(file?.about ?? "", /^PDF · 1\.5 KB · added 26 Dec 2026, 2:15.pm$/);
});

test("recordFiles_AnswerWithoutSizeOrTime_LeavesThemOut", () => {
  assert.deepEqual(recordFiles([{ id: "f-1", fileName: "notes.txt", contentType: "text/plain" }]), [
    { id: "f-1", fileName: "notes.txt", about: "Text" },
  ]);
});

test("recordFiles_EntryWithoutAnIdOrAName_IsLeftOut", () => {
  assert.deepEqual(recordFiles([{ fileName: "a.pdf" }, { id: "f-2" }]), []);
});

test("chosenCountText_Count_ReadsAsASentence", () => {
  assert.equal(chosenCountText(0), "No file is chosen.");
  assert.equal(chosenCountText(1), "1 file is chosen.");
  assert.equal(chosenCountText(3), "3 files are chosen.");
});

test("storingText_OneFileAndSeveral_NamesTheFileOrItsPlace", () => {
  assert.equal(storingText("agreement.pdf", 1, 1), "Storing agreement.pdf…");
  assert.equal(storingText("agreement.pdf", 2, 3), "Storing file 2 of 3…");
});

test("storedText_FilesStoredAndRefused_SaysHowManyAreThere", () => {
  assert.equal(storedText(["agreement.pdf"], 1), "Stored agreement.pdf.");
  assert.equal(storedText(["agreement.pdf", "annexure.pdf"], 2), "Stored 2 files.");
  assert.equal(storedText(["agreement.pdf"], 2), "Stored 1 of 2 files.");
  assert.equal(storedText([], 2), undefined);
});
