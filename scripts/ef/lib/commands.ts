import type { DbContextEntry } from "./contexts.ts";

export const startupProject = "Hosts/Api/Dewiride.Erp.Host.Api";
export const migrationsDirectory = "Persistence/Migrations";
export const connectionStringVariable = "Erp__Platform__Database__ConnectionString";

export type TargetOptions = {
  startupProject?: string;
};

export type BuildOptions = TargetOptions & {
  noBuild?: boolean;
  configuration?: string;
};

export type UpdateOptions = BuildOptions & {
  migration?: string;
};

export type ScriptOptions = BuildOptions & {
  from?: string;
  to?: string;
  idempotent?: boolean;
  output?: string;
};

export function addArguments(context: DbContextEntry, name: string, options: TargetOptions = {}): string[] {
  return ["ef", "migrations", "add", name, ...target(context, options), "--output-dir", migrationsDirectory];
}

export function updateArguments(context: DbContextEntry, options: UpdateOptions = {}): string[] {
  return [
    "ef",
    "database",
    "update",
    ...(options.migration ? [options.migration] : []),
    ...target(context, options),
    ...build(options),
  ];
}

// The design-time API host reads its connection string from the environment, so a connection given on the command line
// reaches dotnet ef that way and never appears in a process list or in the echoed command.
export function connectionEnvironment(connection: string | undefined): Record<string, string> {
  return connection ? { [connectionStringVariable]: connection } : {};
}

export function pendingArguments(context: DbContextEntry, options: BuildOptions = {}): string[] {
  return ["ef", "migrations", "has-pending-model-changes", ...target(context, options), ...build(options)];
}

export function scriptArguments(context: DbContextEntry, options: ScriptOptions = {}): string[] {
  return [
    "ef",
    "migrations",
    "script",
    ...(options.from ? [options.from] : options.to ? ["0"] : []),
    ...(options.to ? [options.to] : []),
    ...target(context, options),
    ...(options.idempotent ? ["--idempotent"] : []),
    ...(options.output ? ["--output", options.output] : []),
    ...build(options),
  ];
}

function target(context: DbContextEntry, options: TargetOptions): string[] {
  return ["--context", context.fullName, "--project", context.project, "--startup-project", options.startupProject ?? startupProject];
}

function build(options: BuildOptions): string[] {
  return [...(options.noBuild ? ["--no-build"] : []), ...(options.configuration ? ["--configuration", options.configuration] : [])];
}
