import { MailIcon } from "lucide-react";

import { platformArea } from "../_shared/platform-area";

export const emailNavigation = {
  id: "platform-email",
  title: "Emails",
  description: "See every email the ERP sends, and why one could not be sent.",
  basePath: "/platform/email",
  featureFlag: "Erp.Modules.Platform.Email",
  permission: "platform.email.messages.read",
  area: platformArea,
  icon: MailIcon,
} as const;
