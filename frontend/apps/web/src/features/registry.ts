import { ThemeToggle } from "@dewiride/erp-ui/components/theme/theme-toggle";

import { clientsNavigation } from "@/features/clients/core";
import { parameterSetsNavigation } from "@/features/compliance/statutory-parameters";
import { gstRegistrationNavigation } from "@/features/finance/core";
import {
  departmentsNavigation,
  designationsNavigation,
  orgChartNavigation,
  peopleNavigation,
} from "@/features/identity/users";
import { approvalsNavigation } from "@/features/platform/approvals";
import { attachmentsNavigation } from "@/features/platform/attachments";
import { auditNavigation } from "@/features/platform/audit";
import { emailNavigation } from "@/features/platform/email";
import { jobsNavigation } from "@/features/platform/jobs";
import { numberingNavigation } from "@/features/platform/numbering";
import { exchangeRatesNavigation, referenceListsNavigation } from "@/features/platform/reference-data";
import { systemInfoNavigation } from "@/features/platform/system-info";
import type { HeaderControl } from "@/shared/layout/header-control";
import type { NavigationEntry } from "@/shared/layout/navigation-entry";

export const navigation: readonly NavigationEntry[] = [
  systemInfoNavigation,
  attachmentsNavigation,
  auditNavigation,
  jobsNavigation,
  emailNavigation,
  referenceListsNavigation,
  exchangeRatesNavigation,
  numberingNavigation,
  approvalsNavigation,
  peopleNavigation,
  orgChartNavigation,
  departmentsNavigation,
  designationsNavigation,
  parameterSetsNavigation,
  clientsNavigation,
  gstRegistrationNavigation,
];

export const headerControls: readonly HeaderControl[] = [{ id: "theme", control: ThemeToggle }];
