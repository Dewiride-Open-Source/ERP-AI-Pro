import { expect, type Locator, type Page } from "@playwright/test";

import type { FileUpload } from "../../../fixtures/files";

import { downloadWith, type DownloadedFile } from "./downloads";

// The files of one record of another module, a card of that record's page.
export class RecordFilesCard {
  readonly card: Locator;
  readonly heading: Locator;
  readonly loading: Locator;
  readonly names: Locator;
  readonly empty: Locator;
  readonly dropZone: Locator;
  readonly chooseFile: Locator;
  readonly announcement: Locator;
  readonly refusal: Locator;
  private readonly fileInput: Locator;

  constructor(
    private readonly page: Page,
    title: string,
  ) {
    this.card = page.getByTestId("record-files");
    this.heading = this.card.getByRole("heading", { name: title, level: 2 });
    this.loading = page.getByTestId("record-files-loading");
    this.names = this.card.getByTestId("record-file-name");
    this.empty = page.getByTestId("record-files-empty");
    this.dropZone = this.card.getByTestId("file-drop-zone");
    this.chooseFile = this.card.getByTestId("file-drop-zone-choose");
    this.announcement = this.card.getByTestId("upload-status").locator("[aria-live=polite]");
    this.refusal = this.card.getByTestId("upload-error");
    this.fileInput = this.card.getByTestId("file-drop-zone-input");
  }

  file(name: string): Locator {
    return this.card
      .getByTestId("record-file")
      .filter({ has: this.page.getByTestId("record-file-name").getByText(name, { exact: true }) });
  }

  downloadButton(name: string): Locator {
    return this.file(name).getByRole("button", { name: `Download ${name}`, exact: true });
  }

  deleteButton(name: string): Locator {
    return this.file(name).getByRole("button", { name: `Delete ${name}`, exact: true });
  }

  error(name: string): Locator {
    return this.file(name).getByTestId("record-file-error");
  }

  // "Choose a file" is disabled until the drop zone has hydrated and while it uploads a file, the times it ignores one.
  async add(file: FileUpload): Promise<void> {
    await expect(this.chooseFile).toBeEnabled();
    await this.fileInput.setInputFiles(file);
  }

  download(name: string): Promise<DownloadedFile> {
    return downloadWith(this.page, this.downloadButton(name));
  }
}
