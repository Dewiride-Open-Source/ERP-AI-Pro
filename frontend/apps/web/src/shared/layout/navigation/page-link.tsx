"use client";

import Link from "next/link";
import { useState, type ComponentProps } from "react";

// The menu and the start page show a link to every page of the ERP at once, and next/link prefetches the page behind each
// link on screen: after every page load and every refresh one request per page of the menu, which the server renders and for
// which the API checks the session. This link has its page prefetched once the pointer or the keyboard reaches it.
export function PageLink({
  onPointerEnter,
  onFocus,
  ...props
}: Omit<ComponentProps<typeof Link>, "prefetch">) {
  const [reached, setReached] = useState(false);

  return (
    <Link
      {...props}
      prefetch={reached ? null : false}
      onPointerEnter={(event) => {
        setReached(true);
        onPointerEnter?.(event);
      }}
      onFocus={(event) => {
        setReached(true);
        onFocus?.(event);
      }}
    />
  );
}
