import { relative, resolve, sep } from "node:path";
import { parseArgs } from "node:util";

import { describedImages, imageNames, isImageName, readImageSet } from "../checks/lib/images/set.ts";
import { repoRoot } from "../checks/lib/walk.ts";
import { committedNotices, writeNotices } from "./lib/images.ts";

const usage = `Usage: node scripts/notices/generate.ts [--image <${imageNames.join("|")}>] [--root <source tree>] [--output <folder>]

Writes THIRD-PARTY-NOTICES.txt and third-party-notices.json of each image that infra/docker/images.json of the source tree describes,
this checkout unless --root names another, into its infra/docker/notices/<image>/ (or <folder>/<image>/).
Needs Docker (the pinned base images are read with docker create and docker cp, never run), the .NET SDK (the hosts are restored
in locked mode and published as api.Dockerfile publishes them), "pnpm install --frozen-lockfile" in the web app's workspace and network
access to Caddy's release on GitHub for the proxy image.`;

const { values, positionals } = parseArgs({
  allowPositionals: true,
  options: {
    image: { type: "string" },
    root: { type: "string", default: repoRoot },
    output: { type: "string" },
    help: { type: "boolean", default: false },
  },
});

if (values.help || positionals.length > 0 || (values.image !== undefined && !isImageName(values.image))) {
  console.log(usage);
  process.exit(values.help ? 0 : 64);
}

try {
  const set = readImageSet(resolve(values.root));
  const images = values.image === undefined ? describedImages(set) : imageNames.filter((image) => image === values.image);
  const output = values.output === undefined ? committedNotices(set) : resolve(values.output);
  for (const written of await writeNotices(set, output, images)) {
    const files = written.files.map(({ path, bytes }) => `${relative(set.root, path).split(sep).join("/")} (${bytes} bytes)`).join(", ");
    console.log(`notices ${written.image}: ${written.components} components, ${written.texts} licence and notice texts: ${files}`);
  }
} catch (error) {
  console.error(`notices: ${(error as Error).message}`);
  process.exit(1);
}
