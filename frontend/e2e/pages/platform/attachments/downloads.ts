import { expect, type Locator, type Page } from "@playwright/test";
import { readFile } from "node:fs/promises";

export type DownloadedFile = { readonly name: string; readonly content: Buffer };

function savesDownloadsFromTheTestOrigin(page: Page): boolean {
  return !(process.platform === "win32" && page.context().browser()?.browserType().name() === "webkit");
}

// Presses a button that downloads a stored file through a link the API makes for it.
export async function downloadWith(page: Page, button: Locator): Promise<DownloadedFile> {
  if (!savesDownloadsFromTheTestOrigin(page)) return fetchOpenedDownload(page, button);
  const started = page.waitForEvent("download");
  await button.click();
  const download = await started;
  return { name: download.suggestedFilename(), content: await readFile(await download.path()) };
}

async function fetchOpenedDownload(page: Page, button: Locator): Promise<DownloadedFile> {
  const opened = await page.evaluateHandle(() => {
    const links: { href: string; name: string }[] = [];
    document.addEventListener(
      "click",
      (event) => {
        if (event.target instanceof HTMLAnchorElement && event.target.hasAttribute("download")) {
          links.push({ href: event.target.href, name: event.target.download });
        }
      },
      { capture: true },
    );
    return links;
  });
  await button.click();
  await expect
    .poll(() => opened.evaluate((links) => links.length), { message: "downloads the page started" })
    .toBe(1);
  const { href, name } = await opened.evaluate(([link]) => link ?? { href: "", name: "" });
  await opened.dispose();
  const response = await page.request.get(href);
  expect(response.status(), "the download link the page opened").toBe(200);
  const disposition = response.headers()["content-disposition"] ?? "";
  expect(disposition, "the download link answers with the file as an attachment").toMatch(/^attachment;/);
  expect(disposition, "the download link names the file").toContain(name);
  return { name, content: await response.body() };
}
