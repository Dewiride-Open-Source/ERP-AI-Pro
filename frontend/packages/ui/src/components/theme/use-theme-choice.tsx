"use client";

import { useTheme } from "next-themes";
import { createContext, use, useState, type ReactNode } from "react";

import { isThemeChoice, type ThemeChoice } from "./theme-choice";

export type { ThemeChoice } from "./theme-choice";

export type ThemeChoiceState = {
  readonly choice: ThemeChoice | undefined;
  readonly openedWith: ThemeChoice | undefined;
  readonly choose: (choice: ThemeChoice) => void;
};

const OpenedWith = createContext<ThemeChoice | undefined>(undefined);

// Keeps the theme this browser held when the page opened, so another one shown later is known to have been chosen since.
export function OpenedWithProvider({ children }: { children: ReactNode }) {
  const { theme } = useTheme();
  const [openedWith] = useState(theme);

  return <OpenedWith value={isThemeChoice(openedWith) ? openedWith : undefined}>{children}</OpenedWith>;
}

// The theme chosen in this browser, as ThemeToggle shows and changes it; a value the browser's storage holds that names no
// theme counts as none.
export function useThemeChoice(): ThemeChoiceState {
  const { theme, setTheme } = useTheme();
  const openedWith = use(OpenedWith);

  return { choice: isThemeChoice(theme) ? theme : undefined, openedWith, choose: setTheme };
}
