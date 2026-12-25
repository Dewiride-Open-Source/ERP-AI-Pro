import type { Permission } from "@dewiride/erp-api-client";
import type { ReactNode } from "react";

type Component<TNode> = (props: object) => TNode;

// The header is on every page. A control that reads nothing is part of the page's first HTML; one that reads its API names the
// skeleton that stands in its place until the answer arrives, so no page waits for it.
export type HeaderControl = {
  id: string;
  featureFlag?: string;
  permission?: Permission;
} & (
  | { control: Component<Awaited<ReactNode>>; skeleton?: undefined }
  | { control: Component<Promise<ReactNode>>; skeleton: Component<Awaited<ReactNode>> }
);
