import assert from "node:assert/strict";
import { test } from "node:test";

import { withChoice, type Choice } from "./ticked-choices.ts";

type Colour = "red" | "green" | "blue";

const colours: readonly Choice<Colour>[] = [
  { value: "red", label: "Red" },
  { value: "green", label: "Green" },
  { value: "blue", label: "Blue" },
];

test("withChoice_AChoiceTickedOrCleared_ChangesOnlyThatChoiceAndKeepsTheOrder", () => {
  assert.deepEqual(withChoice(colours, ["blue"], "red", true), ["red", "blue"]);
  assert.deepEqual(withChoice(colours, ["red", "blue"], "red", false), ["blue"]);
});

test("withChoice_AChoiceThatAlreadyStandsSo_ChangesNothing", () => {
  assert.deepEqual(withChoice(colours, ["green"], "green", true), ["green"]);
  assert.deepEqual(withChoice(colours, [], "blue", false), []);
});
