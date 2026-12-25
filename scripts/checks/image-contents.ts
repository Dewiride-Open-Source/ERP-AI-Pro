import { resolve } from "node:path";
import { parseArgs } from "node:util";

import { imageContentsProblems, readSavedImage } from "./lib/images/contents.ts";
import { imageExpectation, imageNames, isImageName, readImageSet } from "./lib/images/set.ts";
import { repoRoot } from "./lib/walk.ts";

const usage = `Usage: node scripts/checks/image-contents.ts <image reference> --image <${imageNames.join("|")}> [--root <source tree>]

Reads every layer of the image through "docker save" and fails when any layer holds a file the images must never carry,
when /usr/share/doc/erp-ai-pro lacks a licence or notices file of the source tree, or when a label is not the image's own.
infra/docker/images.json of the source tree, this checkout unless --root names another, describes its images.`;

const { positionals, values } = parseArgs({
  allowPositionals: true,
  options: {
    image: { type: "string" },
    root: { type: "string", default: repoRoot },
    help: { type: "boolean", default: false },
  },
});

const [reference] = positionals;
if (values.help || reference === undefined || positionals.length > 1 || !isImageName(values.image)) {
  console.log(usage);
  process.exit(values.help ? 0 : 64);
}

const image = values.image;
let problems: string[];
let summary: string;
try {
  const expectation = imageExpectation(readImageSet(resolve(values.root)), image);
  const archive = await readSavedImage(reference, (path) => expectation.files.has(path));
  problems = imageContentsProblems(archive, expectation);
  summary = `${archive.layers.length} layers, ${archive.layers.reduce((total, layer) => total + layer.entries.length, 0)} entries`;
} catch (error) {
  console.error(`image contents: ${reference}: ${(error as Error).message}`);
  process.exit(1);
}

if (problems.length > 0) {
  console.error(`image contents of ${reference} (${image}):`);
  for (const problem of problems) console.error(`  ${problem}`);
  process.exit(1);
}

console.log(`image contents ok: ${reference} (${image}, ${summary}) holds no forbidden file, the licence and notices files of its source tree and only its own labels`);
