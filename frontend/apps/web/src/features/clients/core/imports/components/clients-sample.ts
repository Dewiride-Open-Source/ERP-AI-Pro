import type { ClientKind } from "@dewiride/erp-api-client";

import { csvText } from "@/shared/imports/csv-records";

import { deductionLabel } from "../../taxes/components/tax-text.ts";

import { clientsFile, exampleMark, kindWords, type ClientsFileColumn } from "./clients-file.ts";

export const clientsSampleName = "clients-sample.csv";

const examples: Readonly<Record<ClientKind, Readonly<Partial<Record<ClientsFileColumn, string>>>>> = {
  registered: {
    gstin: "27AAAAA0000A1Z5",
    legalName: `${exampleMark} Registered Client Private Limited`,
    tradeName: "Registered Client",
    addressLine1: "12 Station Road",
    addressLine2: "Shivajinagar",
    city: "Pune",
    stateCode: "Maharashtra",
    postalCode: "411005",
    countryCode: "India",
    invoiceEmail: "accounts@example.com",
    phoneNumber: "+91 98765 43210",
    currency: "INR",
    paymentDays: "30",
    tan: "PNEA12345B",
    taxDeduction: deductionLabel("technicalServices"),
  },
  unregistered: {
    legalName: `${exampleMark} Unregistered Client`,
    addressLine1: "7 Lake View Road",
    city: "Jaipur",
    stateCode: "Rajasthan",
    postalCode: "302001",
    countryCode: "India",
    phoneNumber: "+91 98765 43210",
    currency: "INR",
    paymentDays: "15",
  },
  specialEconomicZone: {
    gstin: "29AAAAA0000A1Z5",
    legalName: `${exampleMark} SEZ Unit Private Limited`,
    addressLine1: "Plot 4, Export Zone",
    city: "Bengaluru",
    stateCode: "Karnataka",
    postalCode: "560066",
    countryCode: "India",
    invoiceEmail: "accounts@example.com",
    currency: "INR",
    paymentDays: "45",
    taxDeduction: deductionLabel("professionalServices"),
  },
  overseas: {
    legalName: `${exampleMark} Overseas Client Inc.`,
    addressLine1: "100 Main Street",
    city: "Washington, DC",
    postalCode: "20001",
    countryCode: "United States",
    invoiceEmail: "billing@example.com",
    phoneNumber: "+1 202 555 0143",
    currency: "USD",
    paymentDays: "45",
  },
};

// One client of every kind, each named as an example, so a file that still holds one is told to replace it.
export const clientsSample = csvText([
  Object.values(clientsFile.columns),
  ...(Object.keys(examples) as ClientKind[]).map((kind) => {
    const cells: Readonly<Partial<Record<ClientsFileColumn, string>>> = {
      ...examples[kind],
      kind: kindWords[kind],
    };
    return (Object.keys(clientsFile.columns) as ClientsFileColumn[]).map((column) => cells[column] ?? "");
  }),
]);
