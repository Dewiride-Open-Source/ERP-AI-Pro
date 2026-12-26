export interface OrganisationOption {
  readonly value: string;
  readonly label: string;
  readonly description?: string | undefined;
}

export interface DepartmentEntry {
  readonly id: string;
  readonly name: string;
  readonly parentId: string | undefined;
}

export interface DesignationEntry {
  readonly id: string;
  readonly name: string;
}

export interface PersonEntry {
  readonly id: string;
  readonly displayName: string;
  readonly workEmail: string | undefined;
}

export interface ColleagueEntry {
  readonly id: string;
  readonly displayName: string;
  readonly designationName: string | undefined;
  readonly departmentName: string | undefined;
}

export interface KeptEntry {
  readonly id: string;
  readonly name: string | undefined;
}

const collator = new Intl.Collator("en-IN", { sensitivity: "base", numeric: true });

const pathSeparator = " › ";

function byLabel(left: OrganisationOption, right: OrganisationOption): number {
  return collator.compare(left.label, right.label);
}

export function departmentPath(
  department: DepartmentEntry,
  departmentsById: ReadonlyMap<string, DepartmentEntry>,
): string {
  const names: string[] = [];
  const visited = new Set<string>();
  let current: DepartmentEntry | undefined = department;
  while (current !== undefined && !visited.has(current.id)) {
    visited.add(current.id);
    names.unshift(current.name);
    current = current.parentId === undefined ? undefined : departmentsById.get(current.parentId);
  }
  return names.join(pathSeparator);
}

export function departmentOptions(departments: readonly DepartmentEntry[]): OrganisationOption[] {
  const departmentsById = new Map(departments.map((department) => [department.id, department]));
  return departments
    .map((department) => ({ value: department.id, label: departmentPath(department, departmentsById) }))
    .sort(byLabel);
}

export function designationOptions(designations: readonly DesignationEntry[]): OrganisationOption[] {
  return designations
    .map((designation) => ({ value: designation.id, label: designation.name }))
    .sort(byLabel);
}

export function personOptions(
  people: readonly PersonEntry[],
  excludedPersonIds: readonly string[] = [],
  limit = Number.POSITIVE_INFINITY,
): OrganisationOption[] {
  return people
    .filter((person) => !excludedPersonIds.includes(person.id))
    .slice(0, limit)
    .map((person) => ({ value: person.id, label: person.displayName, description: person.workEmail }));
}

// The people of the organisation chart, told apart by what they do, because the chart shows no email.
export function colleagueOptions(people: readonly ColleagueEntry[]): OrganisationOption[] {
  return people.map((person) => ({
    value: person.id,
    label: person.displayName,
    description: [person.designationName, person.departmentName].filter(Boolean).join(" · ") || undefined,
  }));
}

// The designations a record names, once each, for a form that opens although the list of them all cannot be read.
export function keptDesignationOptions(kept: readonly KeptEntry[]): OrganisationOption[] {
  const names = new Map(kept.flatMap(({ id, name }) => (name === undefined ? [] : [[id, name] as const])));
  return designationOptions([...names].map(([id, name]) => ({ id, name })));
}

// A designation a record was saved with stays a choice after it was deleted, so changing the rest of the record keeps it.
export function withKeptDesignations(
  options: readonly OrganisationOption[],
  kept: readonly KeptEntry[],
): OrganisationOption[] {
  const listed = new Set(options.map((option) => option.value));
  const missing = new Map(kept.filter(({ id }) => !listed.has(id)).map((entry) => [entry.id, entry]));
  return [
    ...options,
    ...[...missing.values()].map(({ id, name }) => ({
      value: id,
      label: name === undefined ? "A designation that was deleted" : `${name} (deleted)`,
    })),
  ].sort(byLabel);
}
