// The browser saves the file through a link of this page instead of leaving it, so what the page shows stays as it is.
export function downloadWithoutLeavingPage(url: string, fileName: string): void {
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.hidden = true;
  document.body.append(link);
  link.click();
  link.remove();
}
