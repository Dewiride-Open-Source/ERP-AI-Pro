import { useState } from "react";

import { emailNews, type EmailRow } from "../components/email-rows";

// The page's own readings change the rows without a word, so the list says in a live region what became of an email since the
// reading before. The words stay until another try begins or ends, so a reading without news takes none away before they are
// read, and an email that ends as the one before it did is read out too.
export function useEmailNews(emails: readonly EmailRow[]): string {
  const [latest, setLatest] = useState({ emails, news: "" });
  if (latest.emails !== emails) {
    setLatest({ emails, news: emailNews(latest.emails, emails) ?? latest.news });
  }
  return latest.news;
}
