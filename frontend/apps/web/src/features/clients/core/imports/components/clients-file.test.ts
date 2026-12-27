import assert from "node:assert/strict";
import { test } from "node:test";

import type { ReferenceCodes } from "@/features/platform/reference-data";
import { csvText, readCsvRecords } from "@/shared/imports/csv-records";

import { clientsFile, columnName, readClientsFile, type ClientsFileColumn } from "./clients-file.ts";
import { clientsSample } from "./clients-sample.ts";

type Cells = Readonly<Partial<Record<ClientsFileColumn, string>>>;

const states: Readonly<Record<string, string>> = {
  "08": "Rajasthan",
  "27": "Maharashtra",
  "29": "Karnataka",
};

const countries: Readonly<Record<string, string>> = { IN: "India", US: "United States of America" };

const codes: ReferenceCodes = {
  stateOf: (text) => placeOf(states, text),
  countryOf: (text) => placeOf(countries, text === "United States" ? "US" : text),
  currencyOf: (text) => ["EUR", "INR", "USD"].find((code) => code === text.toUpperCase()),
};

const registered: Cells = {
  kind: "Registered",
  gstin: "27ABCDE1234F1Z5",
  legalName: "Sahyadri Traders",
  addressLine1: "12 Station Road",
  city: "Pune",
  postalCode: "411001",
};

const unregistered: Cells = {
  ...registered,
  kind: "Unregistered",
  gstin: "",
  stateCode: "Rajasthan",
  postalCode: "302001",
};

const overseas: Cells = {
  kind: "Overseas",
  legalName: "Contoso",
  addressLine1: "1 Main Street",
  city: "Austin",
  countryCode: "United States",
  currency: "usd",
};

function placeOf(places: Readonly<Record<string, string>>, text: string) {
  const found = Object.entries(places).find(([code, name]) => code === text || name === text);
  return found === undefined ? undefined : { code: found[0], name: found[1] };
}

function fileOf(...clients: readonly Cells[]): string {
  const columns = Object.entries(clientsFile.columns) as [ClientsFileColumn, string][];
  return csvText([
    columns.map(([, name]) => name),
    ...clients.map((cells) => columns.map(([column]) => cells[column] ?? "")),
  ]);
}

function problemsOf(...clients: readonly Cells[]): string[] {
  return readClientsFile(fileOf(...clients), codes).problems.map((problem) => problem.text);
}

test("readClientsFile_ClientOfEveryKind_IsReadAsTheFormHoldsIt", () => {
  const file = readClientsFile(
    fileOf(
      {
        ...registered,
        gstin: "27abcde1234f1z5",
        paymentDays: "45",
        tan: "PNEA12345B",
        taxDeduction: "technical services",
      },
      unregistered,
      { ...registered, kind: "sez", gstin: "29ABCDE1234F1Z5", stateCode: "29" },
      overseas,
    ),
    codes,
  );

  assert.deepEqual(file.problems, []);
  assert.deepEqual(
    file.rows.map(({ line, place, client }) => [
      line,
      place,
      client.kind,
      client.gstin,
      client.stateCode,
      client.countryCode,
      client.currency,
      client.paymentDays,
      client.taxDeduction,
    ]),
    [
      [2, "Maharashtra", "registered", "27ABCDE1234F1Z5", "", "", "", "45", "technicalServices"],
      [3, "Rajasthan", "unregistered", "", "08", "", "", "30", undefined],
      [4, "Karnataka", "specialEconomicZone", "29ABCDE1234F1Z5", "", "", "", "30", undefined],
      [5, "United States of America", "overseas", "", "", "US", "USD", "30", undefined],
    ],
  );
});

test("readClientsFile_IndiaAndTheRupeeOfAClientInIndia_MayBeWrittenOut", () => {
  assert.deepEqual(
    problemsOf({ ...registered, stateCode: "Maharashtra", countryCode: "India", currency: "INR" }),
    [],
  );
});

test("readClientsFile_RowWithSeveralMistakes_TellsThemTogetherInTheOrderOfTheColumns", () => {
  assert.deepEqual(
    problemsOf({
      ...registered,
      gstin: "27ABCDE",
      legalName: "",
      stateCode: "Maharastra",
      postalCode: "0411",
      countryCode: "United States",
      invoiceEmail: "accounts",
      phoneNumber: "9.19877E+11",
      currency: "USD",
      paymentDays: "400",
      tan: "ABC",
      taxDeduction: "Consulting",
    }),
    [
      "Line 2, GST number: Enter a 15-character GSTIN: two digits, then 13 letters or digits.",
      "Line 2, Legal name: Enter the legal name.",
      'Line 2, State: "Maharastra" is no State or Union Territory today. Write its name or its GST code, such as Maharashtra or 27.',
      "Line 2, PIN or postal code: Enter a 6-digit PIN code that does not start with 0.",
      "Line 2, Country: This kind of client is in India. Write India or leave it empty.",
      "Line 2, Email for invoices: Enter one email address, such as accounts@example.com.",
      "Line 2, Phone: Excel has shortened this number. Set the column to Text in Excel, write the number again, then save the file.",
      "Line 2, Currency: Invoices to a client in India are in rupees. Write INR or leave it empty.",
      "Line 2, Payment due, in days: Enter a whole number of days from 0 to 365.",
      "Line 2, TAN: Enter a 10-character TAN: four letters, five digits, then a letter.",
      'Line 2, Tax held back (TDS): "Consulting" is none of the choices. Write Technical services, Professional services, Work under a contract or Nothing, or leave it empty.',
    ],
  );
});

test("readClientsFile_KindThatIsMissingOrUnknown_IsToldWithTheMistakesInWhatEveryKindHas", () => {
  assert.deepEqual(
    problemsOf(
      { ...registered, kind: "", stateCode: "Maharastra", postalCode: "0411" },
      {
        ...registered,
        kind: "Export",
        city: "",
        invoiceEmail: "accounts",
        phoneNumber: "9.19877E+11",
        paymentDays: "400",
      },
    ),
    [
      "Line 2, Kind of client: Write the kind of client: Registered, Unregistered, SEZ or Overseas.",
      'Line 3, Kind of client: "Export" is no kind of client. Write Registered, Unregistered, SEZ or Overseas.',
      "Line 3, City: Enter the city.",
      "Line 3, Email for invoices: Enter one email address, such as accounts@example.com.",
      "Line 3, Phone: Excel has shortened this number. Set the column to Text in Excel, write the number again, then save the file.",
      "Line 3, Payment due, in days: Enter a whole number of days from 0 to 365.",
    ],
  );
});

test("readClientsFile_WhatAKindDoesNotHave_IsAMistakeInsteadOfBeingLeftOut", () => {
  assert.deepEqual(
    problemsOf(
      { ...unregistered, gstin: "08ABCDE1234F1Z5" },
      {
        ...overseas,
        gstin: "27ABCDE1234F1Z5",
        stateCode: "Texas",
        tan: "PNEA12345B",
        taxDeduction: "Nothing",
      },
    ),
    [
      "Line 2, GST number: An unregistered client has no GST number. Leave it empty, or write Registered as the kind of client.",
      "Line 3, GST number: Leave this empty for a client outside India.",
      "Line 3, State: Leave this empty for a client outside India. Its state stands with the city, such as Austin, TX.",
      "Line 3, TAN: Leave this empty for a client outside India.",
      "Line 3, Tax held back (TDS): Leave this empty for a client outside India.",
    ],
  );
});

test("readClientsFile_PlaceOrCurrencyThatIsMissingOrUnknown_SaysWhatToWrite", () => {
  assert.deepEqual(
    problemsOf(
      { ...unregistered, stateCode: "" },
      { ...overseas, countryCode: "", currency: "" },
      { ...overseas, countryCode: "Atlantis", currency: "Dollar" },
      { ...overseas, countryCode: "India" },
    ),
    [
      "Line 2, State: Write the State or Union Territory.",
      "Line 3, Country: Write the country.",
      "Line 3, Currency: Write the currency.",
      'Line 4, Country: "Atlantis" is no country the ERP knows by that name. Write its two-letter code, such as DE for Germany.',
      'Line 4, Currency: "Dollar" is no currency the ERP knows. Write its three-letter code, such as USD.',
      "Line 5, Country: Choose a country outside India.",
    ],
  );
});

test("readClientsFile_StateThatIsNotTheOneOfTheGstNumber_IsAMistake", () => {
  assert.deepEqual(problemsOf({ ...registered, stateCode: "Karnataka" }), [
    "Line 2, State: The GST number is one of Maharashtra. Correct one of the two, or leave the State empty.",
  ]);
});

test("readClientsFile_GstNumberOfNoState_IsToldWithTheOtherMistakesOfItsRow", () => {
  assert.deepEqual(problemsOf({ ...registered, gstin: "99ABCDE1234F1Z5", city: "" }), [
    "Line 2, GST number: The first two digits of the GSTIN are the GST code of no State or Union Territory today.",
    "Line 2, City: Enter the city.",
  ]);
});

test("readClientsFile_PhoneOfAClientAbroad_IsNeverTakenForAnIndianNumber", () => {
  const message =
    "Write + and the country code, such as +1 202 555 0143. When Excel drops the +, set the column to Text first.";

  assert.deepEqual(
    problemsOf(
      { ...overseas, phoneNumber: "+1 202 555 0143" },
      { ...overseas, phoneNumber: "2025550143" },
      { ...overseas, phoneNumber: "12025550143" },
      { ...registered, phoneNumber: "9876543210" },
    ),
    [`Line 3, Phone: ${message}`, `Line 4, Phone: ${message}`],
  );
});

test("readClientsFile_SameGstNumberTwice_PointsToTheFirstLineEvenWhenThatOneHasAnotherMistake", () => {
  assert.deepEqual(
    problemsOf(
      { ...registered, city: "" },
      { ...registered, legalName: "Again", gstin: "27 abcde 1234 f1z5" },
    ),
    ["Line 2, City: Enter the city.", "Line 3, GST number: Line 2 has the same GST number."],
  );
});

test("readClientsFile_SampleFileAsDownloaded_RefusesItsFourExamples", () => {
  const example =
    "this is an example of the sample file. Delete the line, or write a client of your own in its place.";

  assert.deepEqual(
    readClientsFile(clientsSample, codes).problems.map((problem) => problem.text),
    [2, 3, 4, 5].map((line) => `Line ${line}: ${example}`),
  );
});

test("readClientsFile_SampleFileWithClientsOfOnesOwn_IsReadWithoutAProblem", () => {
  const file = readClientsFile(clientsSample.replaceAll("Example: ", ""), codes);

  assert.deepEqual(file.problems, []);
  assert.deepEqual(
    file.rows.map(({ client, place }) => [client.kind, place]),
    [
      ["registered", "Maharashtra"],
      ["unregistered", "Rajasthan"],
      ["specialEconomicZone", "Karnataka"],
      ["overseas", "United States of America"],
    ],
  );
});

test("clientsSample_Header_HoldsTheSixteenColumnsInTheOrderOfTheForm", () => {
  assert.deepEqual(readCsvRecords(clientsSample)[0]?.cells, [
    "Kind of client",
    "GST number",
    "Legal name",
    "Trade name",
    "Address line 1",
    "Address line 2",
    "City",
    "State",
    "PIN or postal code",
    "Country",
    "Email for invoices",
    "Phone",
    "Currency",
    "Payment due, in days",
    "TAN",
    "Tax held back (TDS)",
  ]);
});

test("columnName_MemberOfTheApi_IsTheNameOfItsColumn", () => {
  assert.equal(columnName("postalCode"), "PIN or postal code");
  assert.equal(columnName("constructor"), undefined);
});
