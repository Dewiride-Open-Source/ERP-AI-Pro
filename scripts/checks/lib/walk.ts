import { readdirSync, statSync } from "node:fs";
import { dirname, join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

export const repoRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");

const ignoredDirectories = new Set([
  ".git",
  ".next",
  "node_modules",
  "artifacts",
  "bin",
  "obj",
  "dist",
  "test-results",
  "playwright-report",
  "screenshots",
  ".pnpm-store",
]);

export function walk(root: string, accept: (file: string) => boolean): string[] {
  const files: string[] = [];
  const visit = (directory: string) => {
    for (const entry of readdirSync(directory, { withFileTypes: true })) {
      if (entry.isDirectory()) {
        if (!ignoredDirectories.has(entry.name)) visit(join(directory, entry.name));
      } else if (entry.isFile()) {
        const file = join(directory, entry.name);
        if (accept(file)) files.push(file);
      }
    }
  };
  if (statSync(root).isDirectory()) visit(root);
  return files;
}

// A source tree need not have each of the folders a check reads; one that has none of them is not a source tree.
export function sourceFolders(root: string, names: readonly string[]): string[] {
  const folders = names.map((name) => join(root, name)).filter((folder) => statSync(folder, { throwIfNoEntry: false })?.isDirectory());
  if (folders.length === 0) throw new Error(`${root} is no source tree: it holds none of ${names.join(", ")}`);
  return folders;
}

export function toRepoPath(file: string, root = repoRoot): string {
  return relative(root, file).split(sep).join("/");
}

export function hasSegment(repoPath: string, segment: string): boolean {
  return repoPath.split("/").includes(segment);
}
