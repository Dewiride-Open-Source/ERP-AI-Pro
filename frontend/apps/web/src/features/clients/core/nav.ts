import { HandshakeIcon } from "lucide-react";

import { clientsArea } from "../_shared/clients-area";

export const clientsNavigation = {
  id: "clients-core-clients",
  title: "Clients",
  description:
    "See the company's clients with their GST numbers, addresses, contacts, payment terms and taxes, and the contracts with them.",
  basePath: "/clients/core/clients",
  featureFlag: "Erp.Modules.Clients.Core",
  permission: "clients.core.clients.read",
  area: clientsArea,
  icon: HandshakeIcon,
} as const;
