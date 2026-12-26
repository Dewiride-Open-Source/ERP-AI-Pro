import { LandmarkIcon } from "lucide-react";

import { financeArea } from "../_shared/finance-area";

export const gstRegistrationNavigation = {
  id: "finance-core-gst-registration",
  title: "GST registration",
  description: "See the company's GST number and its letter of undertaking for each financial year.",
  basePath: "/finance/core/gst-registration",
  featureFlag: "Erp.Modules.Finance.Core",
  permission: "finance.core.gst-registration.read",
  area: financeArea,
  icon: LandmarkIcon,
} as const;
