import type { ThemePreference } from "@dewiride/erp-api-client";

export const themePreferences = ["system", "light", "dark"] as const satisfies readonly ThemePreference[];

export const unsavedChoiceKey = "erp-theme-unsaved";

export const unsavedChoiceLifetimeMs = 2 * 60 * 1000;

// The theme the person's account holds and the id of that choice, which changes whenever the theme does and is null until
// the person first chooses a theme other than system.
export type AccountTheme = { readonly theme: ThemePreference; readonly choiceId: string | null };

// A choice noted in this browser until its save answers: whose it is, the theme, the account's choice it replaced and, for a
// choice made while another save was on its way, the theme of that save.
export type UnsavedChoice = {
  readonly person: string;
  readonly theme: ThemePreference;
  readonly over: string | null;
  readonly after: ThemePreference | null;
};

export type ThemeKeeping = {
  readonly person: string;
  readonly account: AccountTheme;
  readonly accountKnown: boolean;
  readonly openedWith: ThemePreference | undefined;
  readonly previous: ThemePreference | undefined;
  readonly noted: UnsavedChoice | undefined;
  readonly sending: ThemePreference | undefined;
  readonly wanted: ThemePreference | undefined;
};

export type ThemeStep =
  | { readonly kind: "apply"; readonly theme: ThemePreference }
  | { readonly kind: "send"; readonly choice: UnsavedChoice }
  | { readonly kind: "note"; readonly choice: UnsavedChoice }
  | { readonly kind: "forget"; readonly choice: UnsavedChoice }
  | { readonly kind: "none" };

const nothing: ThemeStep = { kind: "none" };

export function isThemePreference(value: unknown): value is ThemePreference {
  return typeof value === "string" && (themePreferences as readonly string[]).includes(value);
}

export function isSameChoice(one: UnsavedChoice, other: UnsavedChoice): boolean {
  return (
    one.person === other.person &&
    one.theme === other.theme &&
    one.over === other.over &&
    one.after === other.after
  );
}

// A choice noted in this browser counts only for the person who made it, and only while the account holds the choice it
// replaced or, for a choice made while another save was on its way, the theme of that save: a page loaded before the
// choice's own save arrived read one of those, while any other theme saved since, here or in another browser, is a later
// choice.
export function startKeeping(
  person: string,
  account: AccountTheme,
  found: UnsavedChoice | undefined,
  openedWith: ThemePreference | undefined,
): ThemeKeeping {
  const counts =
    found?.person === person &&
    (found.over === account.choiceId || (found.after !== null && found.after === account.theme));
  return {
    person,
    account,
    accountKnown: true,
    openedWith,
    previous: undefined,
    noted: counts ? found : undefined,
    sending: undefined,
    wanted: undefined,
  };
}

// Until the browser shows the theme the account holds, the keeper puts that theme in place, so nothing the browser held
// before is saved, unless the browser shows the person's own choice, which is saved instead: one noted here that counts, or
// one made on this page before the keeper knew the account. From then on every change is the person's own choice. One save is
// on its way at a time: a choice made meanwhile waits for its answer and is then saved unless the account holds it by then. A
// theme seen again without a change, as when React runs an effect twice, does nothing.
export function nextThemeStep(
  keeping: ThemeKeeping,
  shown: ThemePreference | undefined,
): [ThemeKeeping, ThemeStep] {
  if (keeping.previous === undefined) {
    const { account, noted, openedWith } = keeping;
    const watching = { ...keeping, previous: shown };
    if (shown === account.theme) return forget(watching);
    const chosen = shown !== undefined && (shown === noted?.theme || shown !== openedWith);
    return chosen ? send(watching, shown) : [keeping, { kind: "apply", theme: account.theme }];
  }

  if (shown === undefined || shown === keeping.previous) return [keeping, nothing];
  const moved = { ...keeping, previous: shown };
  if (moved.sending !== undefined) {
    const choice = choiceOf(moved, shown, moved.sending);
    return [
      { ...moved, noted: choice, wanted: shown === moved.sending ? undefined : shown },
      { kind: "note", choice },
    ];
  }

  return holdsAlready(moved, shown) ? forget(moved) : send(moved, shown);
}

// A save that fails changes nothing on screen, because the theme still applies here, and its note stays, so the next page
// this browser loads saves it again while the account still holds the choice it replaced. The failed save may have reached
// the account all the same, so until an answer or a read says what the account holds, every choice is saved.
export function themeAnswered(
  keeping: ThemeKeeping,
  answer: AccountTheme | undefined,
): [ThemeKeeping, ThemeStep] {
  const settled = {
    ...keeping,
    account: answer ?? keeping.account,
    accountKnown: answer !== undefined,
    sending: undefined,
    wanted: undefined,
  };
  const { wanted } = keeping;
  if (wanted !== undefined && !holdsAlready(settled, wanted)) return send(settled, wanted);
  if (wanted === undefined && answer === undefined) return [settled, nothing];
  return forget(settled);
}

// A later read of the account, as a refresh of the page brings, replaces what the keeper knows unless a save is on its way,
// whose answer is the newer.
export function accountRead(keeping: ThemeKeeping, account: AccountTheme): ThemeKeeping {
  return keeping.sending === undefined ? { ...keeping, account, accountKnown: true } : keeping;
}

// A choice whose save never answered counts for a short while only, so a choice left unsaved long ago never overrides one
// the person has saved since.
export function unsavedChoiceOf(stored: string | null, now: number): UnsavedChoice | undefined {
  if (stored === null) return undefined;
  let parsed: unknown;
  try {
    parsed = JSON.parse(stored);
  } catch {
    return undefined;
  }

  if (typeof parsed !== "object" || parsed === null) return undefined;
  const { person, theme, over, after, chosenAt } = parsed as Record<string, unknown>;
  const fresh = typeof chosenAt === "number" && chosenAt <= now && now - chosenAt <= unsavedChoiceLifetimeMs;
  const replaced = over === null || (typeof over === "string" && over !== "");
  const followed = after === null || isThemePreference(after);
  return fresh &&
    typeof person === "string" &&
    person !== "" &&
    isThemePreference(theme) &&
    replaced &&
    followed
    ? { person, theme, over, after }
    : undefined;
}

export function unsavedChoiceText(choice: UnsavedChoice, now: number): string {
  return JSON.stringify({
    person: choice.person,
    theme: choice.theme,
    over: choice.over,
    after: choice.after,
    chosenAt: now,
  });
}

function holdsAlready(keeping: ThemeKeeping, theme: ThemePreference): boolean {
  return keeping.accountKnown && theme === keeping.account.theme;
}

function choiceOf(
  keeping: ThemeKeeping,
  theme: ThemePreference,
  after: ThemePreference | null,
): UnsavedChoice {
  return { person: keeping.person, theme, over: keeping.account.choiceId, after };
}

function send(keeping: ThemeKeeping, theme: ThemePreference): [ThemeKeeping, ThemeStep] {
  const choice = choiceOf(keeping, theme, null);
  return [
    { ...keeping, noted: choice, sending: theme },
    { kind: "send", choice },
  ];
}

function forget(keeping: ThemeKeeping): [ThemeKeeping, ThemeStep] {
  return keeping.noted === undefined
    ? [keeping, nothing]
    : [
        { ...keeping, noted: undefined },
        { kind: "forget", choice: keeping.noted },
      ];
}
