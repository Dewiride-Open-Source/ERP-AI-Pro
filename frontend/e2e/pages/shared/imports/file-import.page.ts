import { expect, type JSHandle, type Locator, type Page } from "@playwright/test";
import { readFile } from "node:fs/promises";

export type CsvFile = { readonly name: string; readonly mimeType: string; readonly buffer: Buffer };

export type SavedFile = { readonly name: string; readonly content: Buffer };

export const byteOrderMark = "\uFEFF";

export function csvFile(name: string, lines: readonly string[], lineBreak = "\r\n"): CsvFile {
  return { name, mimeType: "text/csv", buffer: Buffer.from(`${lines.join(lineBreak)}${lineBreak}`, "utf8") };
}

function savesDownloadsFromTheTestOrigin(page: Page): boolean {
  return !(process.platform === "win32" && page.context().browser()?.browserType().name() === "webkit");
}

// The parts every page has on which a person chooses a file, checks what is in it and sends its rows.
export class FileImportPage {
  readonly chooser: Locator;
  readonly template: Locator;
  readonly dropZone: Locator;
  readonly chooseFile: Locator;
  readonly fileInput: Locator;
  readonly status: Locator;
  readonly refusal: Locator;
  readonly file: Locator;
  readonly problems: Locator;
  readonly form: Locator;
  readonly summary: Locator;
  readonly note: Locator;
  readonly importButton: Locator;
  readonly outcome: Locator;

  constructor(
    protected readonly page: Page,
    testId: string,
  ) {
    this.chooser = page.getByTestId(`${testId}-file-chooser`);
    this.template = page.getByTestId(`${testId}-template`);
    this.dropZone = page.getByTestId("file-drop-zone");
    this.chooseFile = page.getByTestId("file-drop-zone-choose");
    this.fileInput = page.getByTestId("file-drop-zone-input");
    this.status = page.getByTestId(`${testId}-file-status`);
    this.refusal = page.getByTestId(`${testId}-file-refusal`);
    this.file = page.getByTestId(`${testId}-file`);
    this.problems = page.getByTestId(`${testId}-file-problems`);
    this.form = page.getByTestId(`${testId}-import-form`);
    this.summary = this.form.locator("[data-slot='alert']");
    this.note = page.getByTestId(`${testId}-import-note`);
    this.importButton = page.getByTestId(`${testId}-import`);
    this.outcome = page.getByTestId(`${testId}-import-outcome`);
  }

  // The template button and the drop zone work only through React, so they are disabled in the server's HTML and mark
  // themselves as rendering that state until the page hydrates.
  async waitUntilInteractive(): Promise<void> {
    await expect(this.page.getByRole("main").locator("[data-hydrating]")).toHaveCount(0);
  }

  async choose(file: CsvFile): Promise<void> {
    await expect(this.chooseFile).toBeEnabled();
    await this.fileInput.setInputFiles(file);
  }

  async chooseThroughButton(file: CsvFile): Promise<void> {
    await expect(this.chooseFile).toBeEnabled();
    const chooser = this.page.waitForEvent("filechooser");
    await this.chooseFile.click();
    await (await chooser).setFiles(file);
  }

  // Every text the page tells of the files chosen from here on, those it shows for a moment too.
  async statusTexts(): Promise<JSHandle<string[]>> {
    return this.status.evaluateHandle((status) => {
      const texts: string[] = [];
      new MutationObserver(() => {
        const text = status.textContent;
        if (text !== null && text !== texts.at(-1)) texts.push(text);
      }).observe(status, { childList: true, characterData: true, subtree: true });
      return texts;
    });
  }

  async downloadTemplate(): Promise<SavedFile> {
    if (!savesDownloadsFromTheTestOrigin(this.page)) return this.readSavedFile();
    const started = this.page.waitForEvent("download");
    await this.template.click();
    const download = await started;
    return { name: download.suggestedFilename(), content: await readFile(await download.path()) };
  }

  // Playwright's WebKit on Windows starts no download from an origin whose certificate it was told to accept, and the page's
  // content security policy refuses to fetch the address the page made for the file, so there the file the page handed to
  // that address is kept as it is made and read back once the page clicked the link that saves it.
  private async readSavedFile(): Promise<SavedFile> {
    const saved = await this.page.evaluateHandle(() => {
      const files: { name: string; content: Blob | undefined }[] = [];
      const made: Blob[] = [];
      const createObjectURL = URL.createObjectURL.bind(URL);
      URL.createObjectURL = (object: Blob | MediaSource) => {
        if (object instanceof Blob) made.push(object);
        return createObjectURL(object);
      };
      document.addEventListener(
        "click",
        (event) => {
          if (event.target instanceof HTMLAnchorElement && event.target.hasAttribute("download")) {
            files.push({ name: event.target.download, content: made.at(-1) });
          }
        },
        { capture: true },
      );
      return files;
    });
    await this.template.click();
    await expect
      .poll(() => saved.evaluate((files) => files.length), { message: "files the page saved" })
      .toBe(1);
    const { name, bytes } = await saved.evaluate(async ([file]) => ({
      name: file?.name ?? "",
      bytes: [...new Uint8Array(await (file?.content ?? new Blob()).arrayBuffer())],
    }));
    await saved.dispose();
    return { name, content: Buffer.from(bytes) };
  }
}
