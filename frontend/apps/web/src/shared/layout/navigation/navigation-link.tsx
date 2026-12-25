"use client";

import { SidebarMenuButton, SidebarMenuItem } from "@dewiride/erp-ui/components/ui/sidebar";
import type { Route } from "next";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";

import { currentPage } from "./navigation-trail";
import { PageLink } from "./page-link";

export function NavigationLink({
  href,
  title,
  icon,
  entryPaths,
}: {
  href: Route;
  title: string;
  icon: ReactNode;
  entryPaths: readonly Route[];
}) {
  const current = currentPage(usePathname(), href, entryPaths);

  return (
    <SidebarMenuItem>
      <SidebarMenuButton asChild isActive={current !== undefined} tooltip={title}>
        <PageLink
          href={href}
          aria-current={current === "page" ? "page" : current === "section" ? "true" : undefined}
        >
          {icon}
          <span>{title}</span>
        </PageLink>
      </SidebarMenuButton>
    </SidebarMenuItem>
  );
}
