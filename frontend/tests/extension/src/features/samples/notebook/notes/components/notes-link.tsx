import { Button } from "@dewiride/erp-ui/components/ui/button";
import Link from "next/link";

import { notesNavigation } from "../../nav";
import { countNotes } from "../server/queries";

const counts = new Intl.NumberFormat("en-IN");

export async function NotesLink() {
  const { basePath, icon: Icon } = notesNavigation;
  const count = counts.format(await countNotes());
  return (
    <Button asChild variant="ghost" size="sm">
      <Link href={basePath} prefetch={false} aria-label={`Open the notes, ${count} in all`}>
        <Icon aria-hidden />
        <span className="max-md:hidden">{count}</span>
      </Link>
    </Button>
  );
}
