const combiningMarkPattern = /\p{M}/gu;

const notLetterOrDigitPattern = /[^\p{L}\p{N}]/gu;

export function searchText(text: string): string {
  return text.normalize("NFD").replace(combiningMarkPattern, "").toLowerCase().trim();
}

// People write one name in many ways, so two of them count as the same when they differ only in case, accents, spaces and
// punctuation, or in "&" for "and".
export function nameKey(text: string): string {
  return searchText(text.replaceAll("&", "and")).replace(notLetterOrDigitPattern, "");
}
