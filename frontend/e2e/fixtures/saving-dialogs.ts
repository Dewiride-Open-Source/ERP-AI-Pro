import { expect, type Locator, type Page } from "@playwright/test";

// A dialog that starts to close turns its data-state to "closed" at once but stays on the page through its exit animation, so
// every attempt to close it while it saves is judged by that state, never by visibility.
export async function triesToCloseWhileSaving(
  page: Page,
  dialog: Locator,
  closers: readonly Locator[],
): Promise<void> {
  await page.keyboard.press("Escape");
  await expect(dialog).toHaveAttribute("data-state", "open");
  await page.mouse.click(4, 4);
  await expect(dialog).toHaveAttribute("data-state", "open");
  for (const closer of closers) {
    await expect(closer).toHaveAttribute("aria-disabled", "true");
    await closer.focus();
    await page.keyboard.press("Enter");
    await expect(dialog).toHaveAttribute("data-state", "open");
  }
}
