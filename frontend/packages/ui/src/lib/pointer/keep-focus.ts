import type { MouseEvent } from "react";

// A form checks a box once it loses the focus, and the message it then shows pushes what stands below it away from under the
// mouse before the button is released, which loses the click. A control that leaves the focus where it is gets its click.
export function keepFocus(event: MouseEvent<HTMLElement>): void {
  event.preventDefault();
}
