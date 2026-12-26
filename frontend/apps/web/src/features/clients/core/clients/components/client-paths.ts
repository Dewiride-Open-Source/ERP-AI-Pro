import { clientsNavigation } from "../../nav";

export function clientPath(clientId: string) {
  return `${clientsNavigation.basePath}/${clientId}` as const;
}

export function editClientPath(clientId: string) {
  return `${clientsNavigation.basePath}/${clientId}/edit` as const;
}
