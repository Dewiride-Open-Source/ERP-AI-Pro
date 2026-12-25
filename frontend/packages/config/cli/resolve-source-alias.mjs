import { existsSync, readFileSync, statSync } from "node:fs";
import { registerHooks } from "node:module";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const aliasPrefix = "@/";
const configFile = "tsconfig.json";
const candidateSuffixes = ["", ".ts", "/index.ts"];

const sourceRoots = (readConfig().compilerOptions?.paths?.[`${aliasPrefix}*`] ?? []).map((path) =>
  resolve(path.replace(/\*$/, "")),
);

function readConfig() {
  if (!existsSync(configFile)) return {};
  try {
    return JSON.parse(readFileSync(configFile, "utf8"));
  } catch (cause) {
    throw new Error(
      `${resolve(configFile)} has to be plain JSON, without comments or trailing commas, for the unit tests to read its "${aliasPrefix}*" path.`,
      { cause },
    );
  }
}

function isFile(path) {
  return statSync(path, { throwIfNoEntry: false })?.isFile() ?? false;
}

// A web app imports its source through the "@/*" paths of its tsconfig.json, which Node does not read, so a pure module under
// test that imports shared code through the alias resolves here the way TypeScript and Next.js resolve it: the first of the
// folders that holds the file.
registerHooks({
  resolve(specifier, context, nextResolve) {
    if (!specifier.startsWith(aliasPrefix)) return nextResolve(specifier, context);
    const path = specifier.slice(aliasPrefix.length);
    const file = sourceRoots
      .flatMap((root) => candidateSuffixes.map((suffix) => join(root, path) + suffix))
      .find(isFile);
    return nextResolve(file === undefined ? specifier : pathToFileURL(file).href, context);
  },
});
