import { expect, type Locator } from "@playwright/test";

import type { FileUpload } from "../../../fixtures/files";

// The files a form keeps in the browser until its record is saved.
export class ChosenFilesBox {
  readonly box: Locator;
  readonly chooseFile: Locator;
  readonly files: Locator;
  readonly count: Locator;
  readonly refusal: Locator;
  private readonly fileInput: Locator;

  constructor(form: Locator) {
    this.box = form.getByTestId("chosen-files");
    this.chooseFile = this.box.getByTestId("file-drop-zone-choose");
    this.files = this.box.getByTestId("chosen-file");
    this.count = this.box.getByRole("status");
    this.refusal = this.box.getByTestId("chosen-files-error");
    this.fileInput = this.box.getByTestId("file-drop-zone-input");
  }

  async choose(file: FileUpload): Promise<void> {
    await expect(this.chooseFile).toBeEnabled();
    await this.fileInput.setInputFiles(file);
  }

  removeButton(name: string): Locator {
    return this.box.getByRole("button", { name: `Remove ${name}`, exact: true });
  }
}
