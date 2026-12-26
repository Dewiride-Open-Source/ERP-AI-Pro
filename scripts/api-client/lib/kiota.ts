import { spawnSync } from "node:child_process";
import { copyFileSync, existsSync, mkdirSync, readdirSync, readFileSync, statSync, writeFileSync } from "node:fs";
import { dirname, join, posix, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

export const repoRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
export const backendRoot = join(repoRoot, "backend");
export const documentPath = join(repoRoot, "docs", "openapi", "erp.json");
export const packageRoot = join(repoRoot, "frontend", "packages", "api-client");
export const generatedRoot = join(packageRoot, "src", "generated");

export const clientClassName = "ErpApiClient";
export const clientNamespace = "ErpApi";
export const logFileName = ".kiota.log";
export const lockFileName = "kiota-lock.json";

const manifest = "package.json";
const packageManifests = [manifest, "tsconfig.json", "tsconfig.build.json"];

// What two packages of one client may differ in: the path of the document, which the lock file records relative to its own folder, and
// the licence, which the source tree states whose document the client is generated from.
const ownFields: Readonly<Record<string, string>> = { [lockFileName]: "descriptionLocation", [manifest]: "license" };
const jsonSerializer = "@microsoft/kiota-serialization-json.JsonSerializationWriterFactory";
const jsonDeserializer = "@microsoft/kiota-serialization-json.JsonParseNodeFactory";

// System.CommandLine reads a token that starts with '@' as a response file, so the value stays inside the --option=value token.
export function generateArguments(output: string, document = documentPath): string[] {
  return [
    "kiota",
    "generate",
    "--language",
    "typescript",
    "--openapi",
    document,
    "--class-name",
    clientClassName,
    "--namespace-name",
    clientNamespace,
    "--output",
    output,
    "--clean-output",
    "--exclude-backward-compatible",
    "--structured-mime-types",
    "application/json",
    `--serializer=${jsonSerializer}`,
    `--deserializer=${jsonDeserializer}`,
    "--disable-validation-rules",
    "NoServerEntry",
    "--log-level",
    "warning",
  ];
}

export function generate(output: string, document = documentPath): void {
  if (!existsSync(document)) {
    fail(`'${relative(repoRoot, document)}' does not exist. Refresh it with the OpenAPI snapshot test first.`);
  }

  const result = spawnSync("dotnet", generateArguments(output, document), { cwd: backendRoot, stdio: "inherit" });
  if (result.error) fail(`dotnet kiota could not be started (${result.error.message}). Run 'dotnet tool restore' in backend/.`);
  if (result.status !== 0) fail(`dotnet kiota exited with ${result.status}.`);
}

export type Client = { readonly document: string; readonly package: string };

export const isCommunityClient = (client: Client): boolean => client.package === packageRoot;

export function clientOf(document: string | undefined, folder: string | undefined): Client {
  if ((document === undefined) !== (folder === undefined)) {
    fail("--document and --package go together: the client of another document belongs to another web app.");
  }
  if (document === undefined || folder === undefined) return { document: documentPath, package: packageRoot };

  const client = { document: resolve(document), package: resolve(folder) };
  if (isCommunityClient(client)) {
    fail(`${relative(repoRoot, packageRoot).split(sep).join(posix.sep)} holds the Community's client, which docs/openapi/erp.json alone describes; name a folder of the other web app.`);
  }

  return client;
}

function wrapperFiles(target: string): string[] {
  const source = join(target, "src");
  const modules = existsSync(source) ? readdirSync(source, { withFileTypes: true }).filter((entry) => entry.isFile()) : [];

  return [...packageManifests.filter((file) => existsSync(join(target, file))), ...modules.map((entry) => posix.join("src", entry.name))];
}

const readManifest = (path: string): Record<string, unknown> => JSON.parse(readFileSync(path, "utf8")) as Record<string, unknown>;

function licenseIn(path: string): unknown {
  try {
    return readManifest(path).license;
  } catch (error) {
    if ((error as NodeJS.ErrnoException).code === "ENOENT") return undefined;
    throw error;
  }
}

export function copyWrappers(target: string): void {
  const own = join(target, manifest);
  const license = licenseIn(own);
  mkdirSync(join(target, "src"), { recursive: true });
  for (const file of wrapperFiles(packageRoot)) copyFileSync(join(packageRoot, file), join(target, file));
  if (license !== undefined) writeFileSync(own, `${JSON.stringify({ ...readManifest(own), license }, null, 2)}\n`);
}

export function readWrappers(target: string): Map<string, string> {
  return new Map(wrapperFiles(target).map((file) => [file, normalise(file, readFileSync(join(target, file), "utf8").replaceAll("\r\n", "\n"))]));
}

export function readTree(root: string): Map<string, string> {
  const files = new Map<string, string>();
  if (!existsSync(root)) return files;

  for (const file of walk(root)) {
    const key = relative(root, file).split(sep).join(posix.sep);
    if (key === logFileName) continue;
    files.set(key, normalise(key, readFileSync(file, "utf8").replaceAll("\r\n", "\n")));
  }

  return new Map([...files].sort(([a], [b]) => a.localeCompare(b, "en")));
}

export function normalise(path: string, content: string): string {
  const own = ownFields[path];
  if (own === undefined) return content;

  const held = JSON.parse(content) as Record<string, unknown>;
  delete held[own];

  return JSON.stringify(held, null, 2);
}

export function compareTrees(expected: Map<string, string>, actual: Map<string, string>): string[] {
  const differences: string[] = [];
  for (const [path, content] of expected) {
    if (!actual.has(path)) differences.push(`${path}: missing`);
    else if (actual.get(path) !== content) differences.push(`${path}: content differs`);
  }
  for (const path of actual.keys()) {
    if (!expected.has(path)) differences.push(`${path}: unexpected`);
  }

  return differences.sort((a, b) => a.localeCompare(b, "en"));
}

export function fail(message: string): never {
  console.error(`✖ ${message}`);
  process.exit(1);
}

function* walk(directory: string): Generator<string> {
  for (const entry of readdirSync(directory, { withFileTypes: true }).sort((a, b) => a.name.localeCompare(b.name, "en"))) {
    const full = join(directory, entry.name);
    if (entry.isDirectory()) yield* walk(full);
    else if (statSync(full).isFile()) yield full;
  }
}
