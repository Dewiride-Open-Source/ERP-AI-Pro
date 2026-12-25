import { stripCodeExtension } from "../../checks/lib/web-source.ts";

export const registryPath = "features/registry.ts";

export type SourceFolder = "community" | "own";

export type ComposedFile = { readonly from: SourceFolder; readonly path: string };

export type Composition = { readonly files: readonly ComposedFile[]; readonly problems: readonly string[] };

const moduleFile = /^features\/([^/]+)\/(?!_shared\/)([^/]+)\//;

// Next.js reads its routes and entry files (proxy.ts, the instrumentation) from one folder alone, so those of both source folders
// are copied into the app's own. Every other file stays where it is and is found through the "@/*" path of the app's
// tsconfig.json, which looks in the app's source folder first: a file both folders name alike would replace the Community's unseen.
export function compose(community: readonly string[], own: readonly string[]): Composition {
  return {
    files: [
      ...community.filter(isRouteOrEntryFile).map((path): ComposedFile => ({ from: "community", path })),
      ...own.filter(isRouteOrEntryFile).map((path): ComposedFile => ({ from: "own", path })),
    ],
    problems: [...registryProblems(own), ...sharedModuleProblems(community, own), ...sharedPathProblems(community, own)],
  };
}

function isRouteOrEntryFile(path: string): boolean {
  return path.startsWith("app/") || !path.includes("/");
}

function registryProblems(own: readonly string[]): string[] {
  return own.includes(registryPath)
    ? []
    : [`src/${registryPath} is missing: it lists the menu's pages and the header's controls, the Community's and your own`];
}

function sharedModuleProblems(community: readonly string[], own: readonly string[]): string[] {
  const modules = new Set(community.map(moduleOf));
  return [...new Set(own.map(moduleOf))]
    .filter((module) => module !== undefined && modules.has(module))
    .map((module) => `src/${module} is a module of the Community: give yours a folder of its own`);
}

function sharedPathProblems(community: readonly string[], own: readonly string[]): string[] {
  const taken = new Set(community.map(importedPath));
  return own
    .filter((path) => path !== registryPath && moduleOf(path) === undefined && taken.has(importedPath(path)))
    .map((path) => `src/${path} is a file of the Community: give yours a path of its own`);
}

function moduleOf(path: string): string | undefined {
  const [, domain, module] = moduleFile.exec(fold(path)) ?? [];
  return domain === undefined || module === undefined ? undefined : `features/${domain}/${module}/`;
}

// An import names a code file without its ending and a folder's index by the folder, so two files that differ in these alone
// are one to it.
function importedPath(path: string): string {
  return stripCodeExtension(fold(path)).replace(/\/index$/, "");
}

export function fold(path: string): string {
  return path.toLowerCase();
}
