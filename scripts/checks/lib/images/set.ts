import { readFileSync } from "node:fs";
import { join } from "node:path";

import type { ImageExpectation } from "./contents.ts";

export type ImageName = "api" | "web" | "proxy";

export type ImageDescription = { readonly title: string; readonly description: string; readonly licences: string };

// The projects whose programs the image holds, by their paths from the tree's backend folder.
export type ApiImage = ImageDescription & { readonly hosts: readonly string[] };

// The folder of the pnpm workspace, from the tree's root, and the web app's folder in it, as pnpm-lock.yaml names it.
export type WebImage = ImageDescription & { readonly workspace: string; readonly app: string };

export type ImageSet = {
  readonly root: string;
  readonly product: string;
  readonly registry: string;
  readonly repository: string;
  readonly vendor: string;
  readonly copyright: string;
  readonly statement: readonly string[];
  readonly licenceFiles: Readonly<Record<string, string>>;
  readonly images: { readonly api?: ApiImage; readonly web?: WebImage; readonly proxy?: ImageDescription };
};

type JsonObject = Readonly<Record<string, unknown>>;

export const imageNames: readonly ImageName[] = ["api", "web", "proxy"];

export const isImageName = (value: string | undefined): value is ImageName => imageNames.some((image) => image === value);

export const documentationFolder = "usr/share/doc/erp-ai-pro";

export const noticesFiles = ["THIRD-PARTY-NOTICES.txt", "third-party-notices.json"] as const;

export const imageSetFile = "infra/docker/images.json";

const copyrightPlace = "{copyright}";
const descriptionKeys = ["title", "description", "licences"];
const imageKeys: Readonly<Record<ImageName, readonly string[]>> = { api: [...descriptionKeys, "hosts"], web: [...descriptionKeys, "workspace", "app"], proxy: descriptionKeys };

function objectOf(value: unknown, name: string): JsonObject {
  if (typeof value !== "object" || value === null || Array.isArray(value) || Object.keys(value).length === 0) throw new Error(`${name} is not an object that holds something`);
  return value as JsonObject;
}

function objectWith(value: unknown, keys: readonly string[], name: string): JsonObject {
  const held = objectOf(value, name);
  const problems = [...keys.filter((key) => !(key in held)).map((key) => `lacks ${key}`), ...Object.keys(held).filter((key) => !keys.includes(key)).map((key) => `holds ${key}, which nothing reads`)];
  if (problems.length > 0) throw new Error(`${name} ${problems.join(" and ")}`);
  return held;
}

function textOf(value: unknown, name: string, shape = /^\S(?:.*\S)?$/): string {
  if (typeof value !== "string" || !shape.test(value)) throw new Error(`${name} is ${JSON.stringify(value)}, which does not match ${shape}`);
  return value;
}

function textsOf(value: unknown, name: string): Record<string, string> {
  return Object.fromEntries(Object.entries(objectOf(value, name)).map(([key, text]) => [key, textOf(text, `${name}.${key}`)]));
}

function listOf(value: unknown, name: string): string[] {
  if (!Array.isArray(value) || value.length === 0) throw new Error(`${name} is not a list that holds something`);
  return value.map((text, index) => textOf(text, `${name}[${index}]`));
}

function copyrightOf(root: string, vendor: string): string {
  const opening = "Copyright (c) ";
  const line = readFileSync(join(root, "README.md"), "utf8")
    .split(/\r?\n/)
    .find((candidate) => candidate.startsWith(opening) && /^\d{4}(?:-\d{4})? /.test(candidate.slice(opening.length)) && candidate.includes(` ${vendor}.`));
  if (line === undefined) throw new Error(`README.md of ${root} states no copyright line of ${vendor}`);
  return line.slice(0, line.indexOf(` ${vendor}.`) + vendor.length + 2);
}

function statementOf(value: unknown, copyright: string, licenceFiles: readonly string[]): string[] {
  const lines = listOf(value, "statement");
  if (lines.filter((line) => line.includes(copyrightPlace)).length !== 1) throw new Error(`statement does not say ${copyrightPlace} on one line`);
  const text = lines.map((line) => line.replace(copyrightPlace, copyright));
  const unnamed = licenceFiles.filter((file) => !text.some((line) => line.split(/[\s,;]+/).some((word) => word.replace(/\.$/, "") === `/${documentationFolder}/${file}`)));
  if (unnamed.length > 0) throw new Error(`statement does not name ${unnamed.map((file) => `/${documentationFolder}/${file}`).join(", ")}`);
  return text;
}

function imagesOf(value: unknown): ImageSet["images"] {
  const images = objectOf(value, "images");
  const unknown = Object.keys(images).filter((name) => !isImageName(name));
  if (unknown.length > 0) throw new Error(`images holds ${unknown.join(", ")}, not only ${imageNames.join(", ")}`);
  return Object.fromEntries(
    Object.entries(images).map(([name, image]) => {
      const { hosts, ...texts } = objectWith(image, imageKeys[name as ImageName], `images.${name}`);
      return [name, { ...textsOf(texts, `images.${name}`), ...(hosts === undefined ? {} : { hosts: listOf(hosts, `images.${name}.hosts`) }) }];
    }),
  );
}

export function readImageSet(root: string): ImageSet {
  const path = join(root, imageSetFile);
  try {
    const set = objectWith(JSON.parse(readFileSync(path, "utf8")), ["product", "registry", "repository", "vendor", "licenceFiles", "statement", "images"], "the file");
    const vendor = textOf(set.vendor, "vendor");
    const copyright = copyrightOf(root, vendor);
    const licenceFiles = textsOf(set.licenceFiles, "licenceFiles");
    return {
      root,
      product: textOf(set.product, "product"),
      registry: textOf(set.registry, "registry", /^[a-z0-9.-]+(?:\/[a-z0-9]+(?:[._-]+[a-z0-9]+)*)+$/),
      repository: textOf(set.repository, "repository", /^https:\/\/[^\s?#]*[^\s?#/]$/),
      vendor,
      copyright,
      statement: statementOf(set.statement, copyright, Object.keys(licenceFiles)),
      licenceFiles,
      images: imagesOf(set.images),
    };
  } catch (error) {
    throw new Error(`${path}: ${(error as Error).message}`);
  }
}

export const describedImages = (set: ImageSet): ImageName[] => imageNames.filter((image) => set.images[image] !== undefined);

export function describedImage<Name extends ImageName>(set: ImageSet, image: Name): NonNullable<ImageSet["images"][Name]> {
  const description = set.images[image];
  if (description === undefined) throw new Error(`${join(set.root, imageSetFile)} describes no ${image} image`);
  return description as NonNullable<ImageSet["images"][Name]>;
}

export const imageRepository = (set: ImageSet, image: ImageName): string => `${set.registry}/${image}`;

export function imageExpectation(set: ImageSet, image: ImageName): ImageExpectation {
  const { title, description, licences } = describedImage(set, image);
  const copyOf = (file: string, path: string): [string, Uint8Array] => [`${documentationFolder}/${file}`, readFileSync(join(set.root, path))];
  return {
    labels: {
      "org.opencontainers.image.title": title,
      "org.opencontainers.image.description": description,
      "org.opencontainers.image.source": set.repository,
      "org.opencontainers.image.url": set.repository,
      "org.opencontainers.image.documentation": `${set.repository}/tree/main/docs`,
      "org.opencontainers.image.vendor": set.vendor,
      "org.opencontainers.image.licenses": licences,
    },
    files: new Map([...Object.entries(set.licenceFiles).map(([file, path]) => copyOf(file, path)), ...noticesFiles.map((file) => copyOf(file, join("infra", "docker", "notices", image, file)))]),
  };
}
