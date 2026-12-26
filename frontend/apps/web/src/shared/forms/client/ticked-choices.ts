export interface Choice<TValue extends string> {
  readonly value: TValue;
  readonly label: string;
}

// The ticked values keep the order of the choices, whatever the order they were ticked in.
export function withChoice<TValue extends string>(
  choices: readonly Choice<TValue>[],
  ticked: readonly TValue[],
  value: TValue,
  tick: boolean,
): TValue[] {
  return choices
    .map((choice) => choice.value)
    .filter((candidate) => (candidate === value ? tick : ticked.includes(candidate)));
}
