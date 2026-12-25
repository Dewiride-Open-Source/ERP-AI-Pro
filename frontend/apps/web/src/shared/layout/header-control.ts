import type { Permission } from "@dewiride/erp-api-client";
import type { ComponentType } from "react";

export type HeaderControl = {
  id: string;
  control: ComponentType;
  featureFlag?: string;
  permission?: Permission;
};
