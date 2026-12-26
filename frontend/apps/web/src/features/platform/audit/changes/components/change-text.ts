import type {
  ChangeActorKind,
  ChangedValueResponse,
  ChangeOperation,
  ChangeRecordResponse,
  ChangeValueKind,
} from "@dewiride/erp-api-client";
import { formatDisplayDate } from "@dewiride/erp-ui/lib/calendar-date";

import { formatDateTimeIst } from "@/shared/format/dates";

interface RecordType {
  readonly label: string;
  readonly noun: string;
  readonly createdVerb?: string;
  readonly onePerSubject?: boolean;
  readonly namedItself?: boolean;
}

// A change key the API records but this table does not know yet shows as the key itself, so a new kind of record is never
// left out of the history.
const recordTypes = new Map<string, RecordType>([
  ["identity.users.people", { label: "Person", noun: "person" }],
  ["identity.users.departments", { label: "Department", noun: "department" }],
  ["identity.users.designations", { label: "Designation", noun: "designation" }],
  ["identity.users.positions", { label: "Move", noun: "move" }],
  [
    "identity.users.themes",
    { label: "Colour theme", noun: "colour theme", createdVerb: "set", onePerSubject: true },
  ],
  ["platform.attachments.files", { label: "File", noun: "file", createdVerb: "uploaded", namedItself: true }],
  ["platform.reference-data.countries", { label: "Country", noun: "country" }],
  ["platform.reference-data.indian-states", { label: "GST State code", noun: "GST State code" }],
  ["platform.reference-data.exchange-rates", { label: "Exchange rate", noun: "exchange rate" }],
  ["platform.numbering.series", { label: "Document numbering", noun: "numbering" }],
  ["platform.numbering.series-years", { label: "Numbering year", noun: "numbering year" }],
  [
    "platform.approvals.requests",
    { label: "Approval request", noun: "approval request", createdVerb: "submitted" },
  ],
  ["platform.approvals.steps", { label: "Approval step", noun: "step" }],
  [
    "platform.approvals.kind-settings",
    { label: "Approval setting", noun: "approval setting", createdVerb: "set up" },
  ],
  ["compliance.statutory-parameters.parameter-sets", { label: "Parameter set", noun: "parameter set" }],
  ["compliance.statutory-parameters.parameter-versions", { label: "Parameter set version", noun: "version" }],
  ["compliance.statutory-parameters.parameter-rows", { label: "Parameter set entry", noun: "entry" }],
  ["clients.core.clients", { label: "Client", noun: "client" }],
  ["clients.core.contacts", { label: "Contact", noun: "contact", namedItself: true }],
  ["clients.core.engagements", { label: "Contract", noun: "contract" }],
  ["clients.core.engagement-rates", { label: "Rate of a contract", noun: "rate", namedItself: true }],
  [
    "clients.core.engagement-milestones",
    { label: "Milestone of a contract", noun: "milestone", namedItself: true },
  ],
  ["finance.core.gst-registrations", { label: "GST registration", noun: "GST registration" }],
  [
    "finance.core.letters-of-undertaking",
    { label: "Letter of undertaking", noun: "letter of undertaking", namedItself: true },
  ],
]);

const operationLabels: Readonly<Record<ChangeOperation, string>> = {
  created: "Created",
  updated: "Changed",
  deleted: "Deleted",
  restored: "Restored",
};

const operationVerbs: Readonly<Record<ChangeOperation, string>> = {
  created: "created",
  updated: "changed",
  deleted: "deleted",
  restored: "restored",
};

const abbreviations: ReadonlyMap<string, string> = new Map([
  ["gstin", "GSTIN"],
  ["pan", "PAN"],
  ["tan", "TAN"],
]);

const wordPattern = /[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+/g;

const wholeNumber = /^-?\d+$/;

const byteCount = new Intl.NumberFormat("en-IN");

export const notSet = "Not set";

// What the history says of a value the ERP keeps encrypted: that there was one, never which.
export const notShown = "Not shown";

export interface ChangeSentence {
  readonly actor: string;
  readonly action: string;
  readonly record?: NamedRecord | undefined;
  readonly subject: string | undefined;
}

export interface NamedRecord {
  readonly name: string;
  readonly relation: string;
}

export interface ShownValue {
  readonly label: string;
  readonly value: string;
  readonly was?: string | undefined;
}

// A change reads as the values it changed, each beside the value the field held before; a creation as the values it was
// created with and a removal as the values it had, both without the fields that were empty.
export type ValueReading = "changed" | "created" | "removed";

export interface ShownValues {
  readonly reading: ValueReading;
  readonly values: readonly ShownValue[];
}

export function recordTypeLabel(changeKey: string): string {
  return recordTypes.get(changeKey)?.label ?? changeKey;
}

export function operationLabel(operation: ChangeOperation): string {
  return operationLabels[operation];
}

export function actorText(kind: ChangeActorKind | null | undefined, name: string | null | undefined): string {
  switch (kind) {
    case "system":
      return "The ERP";
    case "anonymous":
      return "Someone not signed in";
    default:
      return nonEmpty(name) ?? "Unknown person";
  }
}

export function actorChangesLinkText(
  kind: ChangeActorKind | null | undefined,
  name: string | null | undefined,
): string {
  switch (kind) {
    case "system":
      return "Show changes by the ERP";
    case "anonymous":
      return "Show changes made without signing in";
    default:
      return `Show changes by ${nonEmpty(name) ?? "this person"}`;
  }
}

export function recordHistoryLinkText(subjectName: string | null | undefined): string {
  const name = nonEmpty(subjectName);
  return name === undefined ? "Show the history of this record" : `Show the history of ${name}`;
}

// A record filed under another, such as a move under its person, is named through the record it is filed under; one its
// subject holds only one of, such as a person's colour theme, is the one of that subject, and one that people know by a name
// of its own, such as a contact of a client or a file of a record, carries that name too.
export function changeSentence(change: ChangeRecordResponse): ChangeSentence {
  const operation = change.operation ?? "updated";
  const entityType = change.entityType ?? "";
  const subjectType = change.subjectType ?? entityType;
  const verb =
    (operation === "created" ? recordTypes.get(entityType)?.createdVerb : undefined) ??
    operationVerbs[operation];
  const noun = recordNoun(entityType);
  const actor = actorText(change.actorKind, change.actorName);
  const subject = nonEmpty(change.subjectName);

  if (subjectType === entityType) {
    return {
      actor,
      action: subject === undefined ? `${verb} ${withArticle(noun)}` : `${verb} the ${noun}`,
      subject,
    };
  }
  const relation = subject === undefined ? `of ${withArticle(recordNoun(subjectType))}` : "of";
  const name = recordTypes.get(entityType)?.namedItself === true ? nonEmpty(change.entityName) : undefined;
  if (name !== undefined)
    return { actor, action: `${verb} the ${noun}`, record: { name, relation }, subject };
  const record = recordTypes.get(entityType)?.onePerSubject === true ? `the ${noun}` : withArticle(noun);
  return { actor, action: `${verb} ${record} ${relation}`, subject };
}

export function shownValues(
  operation: ChangeOperation | null | undefined,
  changes: readonly ChangedValueResponse[],
): ShownValues {
  if (operation === "created") return { reading: "created", values: snapshot(changes, "after") };
  if (operation === "deleted" && changes.every((change) => isEmpty(change.after))) {
    return { reading: "removed", values: snapshot(changes, "before") };
  }
  return {
    reading: "changed",
    values: changes.map((change) => ({
      label: propertyLabel(change.property ?? "", change.reference),
      value: valueText(change.kind, change.after, change.afterName),
      was: valueText(change.kind, change.before, change.beforeName),
    })),
  };
}

export function snapshotSummary(reading: Exclude<ValueReading, "changed">, count: number): string {
  const values = count === 1 ? "1 value" : `${count} values`;
  return reading === "created" ? `Created with ${values}` : `Had ${values} when deleted`;
}

// A reference names the record it points at, so its field reads "Department" rather than "Department id"; a member called as
// the value it belongs to, such as the amount of an amount of money, reads as that value.
export function propertyLabel(property: string, reference?: string | null): string {
  const words = property
    .split(".")
    .filter((segment, index, segments) => segment !== segments[index - 1])
    .flatMap((segment) => segment.match(wordPattern) ?? [])
    .map((word) => word.toLowerCase());
  if (nonEmpty(reference) !== undefined && words.length > 1 && words.at(-1) === "id") words.pop();
  return words.length === 0
    ? property
    : sentenceCase(words.map((word) => abbreviations.get(word) ?? word).join(" "));
}

// Each value is read by the kind the API recorded for its field, never by its look: "true" is Yes only in a yes-or-no field.
export function valueText(
  kind: ChangeValueKind | null | undefined,
  value: string | null | undefined,
  name?: string | null,
): string {
  if (value === null || value === undefined || value === "") return notSet;
  switch (kind) {
    case "boolean":
      return booleanText(value);
    case "date":
      return formatDisplayDate(value);
    case "instant":
      return instantText(value);
    case "enum":
      return enumText(value);
    case "list":
      return listText(value);
    case "reference":
      return nonEmpty(name) ?? value;
    case "binary":
      return binaryText(value);
    case "withheld":
      return notShown;
    default:
      return value;
  }
}

function snapshot(changes: readonly ChangedValueResponse[], side: "before" | "after"): ShownValue[] {
  return changes.flatMap((change) => {
    const value = side === "after" ? change.after : change.before;
    if (isEmpty(value)) return [];
    return [
      {
        label: propertyLabel(change.property ?? "", change.reference),
        value: valueText(change.kind, value, side === "after" ? change.afterName : change.beforeName),
      },
    ];
  });
}

function recordNoun(changeKey: string): string {
  return recordTypes.get(changeKey)?.noun ?? changeKey;
}

function withArticle(noun: string): string {
  return `${/^[aeiou]/i.test(noun) ? "an" : "a"} ${noun}`;
}

function booleanText(value: string): string {
  if (value === "true") return "Yes";
  return value === "false" ? "No" : value;
}

function instantText(value: string): string {
  const instant = new Date(value);
  return Number.isNaN(instant.getTime()) ? value : formatDateTimeIst(instant);
}

function enumText(value: string): string {
  const words = value.match(wordPattern);
  return wholeNumber.test(value) || words === null
    ? value
    : sentenceCase(words.map((word) => word.toLowerCase()).join(" "));
}

function listText(value: string): string {
  let elements: unknown;
  try {
    elements = JSON.parse(value);
  } catch {
    return value;
  }
  if (!Array.isArray(elements)) return value;
  if (elements.length === 0) return "None";
  return elements
    .map((element: unknown) => {
      if (element === null) return notSet;
      return typeof element === "string" ? element : JSON.stringify(element);
    })
    .join(", ");
}

function binaryText(value: string): string {
  const bytes = Math.max(0, Math.floor((value.length * 3) / 4) - base64Padding(value));
  return bytes === 1 ? "Binary data, 1 byte" : `Binary data, ${byteCount.format(bytes)} bytes`;
}

function base64Padding(value: string): number {
  if (value.endsWith("==")) return 2;
  return value.endsWith("=") ? 1 : 0;
}

function sentenceCase(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}

function isEmpty(value: string | null | undefined): boolean {
  return value === null || value === undefined || value === "";
}

function nonEmpty(text: string | null | undefined): string | undefined {
  return text === null || text === undefined || text === "" ? undefined : text;
}
