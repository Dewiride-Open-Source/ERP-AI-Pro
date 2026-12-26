"use client";

import { findColleagues } from "../server/actions";

import { PersonPicker, type PersonPickerProps } from "./person-picker";

export type ColleaguePickerProps = Omit<PersonPickerProps, "find">;

// For the forms of other modules: the value is the id of a person's record, and the people are those who work in the company
// today.
export function ColleaguePicker(props: ColleaguePickerProps) {
  return <PersonPicker {...props} find={findColleagues} />;
}
