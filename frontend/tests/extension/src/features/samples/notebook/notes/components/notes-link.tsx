import { Button } from "@dewiride/erp-ui/components/ui/button";
import Link from "next/link";

import { notesNavigation } from "../../nav";

export function NotesLink() {
  const { basePath, icon: Icon } = notesNavigation;
  return (
    <Button asChild variant="ghost" size="icon">
      <Link href={basePath} prefetch={false} aria-label="Open the notes">
        <Icon aria-hidden />
      </Link>
    </Button>
  );
}
