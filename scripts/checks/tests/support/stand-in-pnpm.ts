import { mkdirSync, writeFileSync } from 'node:fs';
import { delimiter, join } from 'node:path';

export const pnpmAnswer = 'pnpm.json';

// Puts a pnpm that prints the answer lying in the folder it runs in before every other, for sh and for cmd.exe.
export function standInPnpm(folder: string): NodeJS.ProcessEnv {
  mkdirSync(folder);
  writeFileSync(join(folder, 'pnpm'), `#!/bin/sh\ncat ${pnpmAnswer}\n`, { mode: 0o755 });
  writeFileSync(join(folder, 'pnpm.cmd'), `@type ${pnpmAnswer}\r\n`);
  return { ...process.env, PATH: `${folder}${delimiter}${process.env.PATH ?? ''}` };
}
