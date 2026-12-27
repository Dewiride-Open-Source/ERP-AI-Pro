import {
  addClient,
  clientsApi,
  findClients,
  registeredClient,
  removeClients,
  uniqueGstin,
  type AddedClient,
} from "../../../../fixtures/records/client-records";
import { uniquePrefix } from "../../../../fixtures/records/person-records";
import { holdServerFunctionCalls, isServerFunctionCall } from "../../../../fixtures/server-functions";
import { expect, forEachTheme, test, themes } from "../../../../fixtures/test";
import { ClientTaxes } from "../../../../pages/clients/core/client-taxes.page";
import { ClientPage } from "../../../../pages/clients/core/client.page";
import { clientsPath, ClientsPage, importClientsPath } from "../../../../pages/clients/core/clients.page";
import {
  clientsCsv,
  clientsFileColumns,
  ImportClientsPage,
  type ClientLine,
} from "../../../../pages/clients/core/import-clients.page";
import { byteOrderMark, csvFile } from "../../../../pages/shared/imports/file-import.page";
import { AppShell } from "../../../../pages/shared/layout/app-shell.page";

const exampleRefused =
  "this is an example of the sample file. Delete the line, or write a client of your own in its place.";

const nothingNew = "Every client of clients.csv is there already, so there is nothing to add.";

const withoutGstNumber =
  "2 of the new clients have no GST number, so the ERP cannot tell whether they are there already. If they are, delete their lines and choose the file again.";

const maxFileBytes = 524_288;

function registeredLine(legalName: string, cells: ClientLine = {}): ClientLine {
  return {
    "Kind of client": "Registered",
    "GST number": uniqueGstin("29"),
    "Legal name": legalName,
    "Address line 1": "14 Residency Road",
    City: "Bengaluru",
    "PIN or postal code": "560025",
    ...cells,
  };
}

function idOf(clients: readonly AddedClient[], legalName: string): string {
  const client = clients.find((listed) => listed.legalName === legalName);
  expect(client, `the client ${legalName}`).toBeDefined();
  return client?.id ?? "";
}

test.describe("adding clients from a file", () => {
  test.use({ persona: "administrator" });

  forEachTheme(
    "opens from the list, names the columns of a file and takes the sample file once its examples are replaced",
    async ({ page, capture }) => {
      const listPage = new ClientsPage(page);
      const importPage = new ImportClientsPage(page);
      await listPage.goto();
      await listPage.waitUntilInteractive();
      await listPage.importLink.click();
      await expect(page).toHaveURL((url) => url.pathname === importClientsPath);
      await expect(importPage.heading).toBeVisible();
      await importPage.waitUntilInteractive();
      await expect(page).toHaveTitle("Add clients from a file · ERP-AI-Pro");
      await expect(importPage.columns.getByRole("term")).toHaveText([...clientsFileColumns]);
      await expect(importPage.columns.getByRole("definition")).toHaveCount(clientsFileColumns.length);
      await expect(importPage.importButton).toHaveCount(0);
      await capture("import-clients");

      const sample = await importPage.downloadTemplate();
      expect(sample.name).toBe("clients-sample.csv");
      const [header, ...examples] = sample.content.toString("utf8").trimEnd().split("\r\n");
      expect(`${header}\r\n`).toBe(`${byteOrderMark}${clientsCsv("", []).buffer.toString("utf8")}`);
      expect(examples, "one example of every kind of client").toHaveLength(4);

      await importPage.choose({ name: sample.name, mimeType: "text/csv", buffer: sample.content });
      await expect(importPage.status).toHaveText(
        "clients-sample.csv has 4 problems, so it cannot be imported yet. Correct them in the file, then choose it again.",
      );
      await expect(importPage.problems.getByRole("listitem")).toHaveText(
        examples.map((_, index) => `Line ${index + 2}: ${exampleRefused}`),
      );
      await expect(importPage.added).toHaveCount(0);
      await expect(importPage.importButton).toHaveCount(0);
      await capture("import-clients-sample", importPage.file);

      // Windows gives a CSV file the type of the program that opens it, Excel's where Excel is installed.
      await importPage.choose({
        name: sample.name,
        mimeType: "application/vnd.ms-excel",
        buffer: Buffer.from(sample.content.toString("utf8").replaceAll("Example: ", "")),
      });
      await expect(importPage.status).toHaveText("clients-sample.csv holds 4 new clients.");
      await expect(importPage.importButton).toHaveText("Add 4 clients");
    },
  );

  forEachTheme(
    "refuses a file it cannot read, one that is too large and one that lacks a column",
    async ({ page, capture }) => {
      const importPage = new ImportClientsPage(page);
      await importPage.goto();

      for (const { file, refusal } of [
        {
          file: { name: "clients.xlsx", mimeType: "text/csv", buffer: Buffer.from([0x50, 0x4b, 0x03, 0x04]) },
          refusal:
            "clients.xlsx is not a CSV file. In Excel, save the sheet as CSV UTF-8 (Comma delimited), then choose that file.",
        },
        {
          file: {
            name: "clients.csv",
            mimeType: "text/csv",
            buffer: Buffer.from("Kind of client,Legal name\r\nOverseas,Zürich AG\r\n", "latin1"),
          },
          refusal:
            "clients.csv is not saved as UTF-8 text. In Excel, save it as CSV UTF-8 (Comma delimited), then choose it again.",
        },
        {
          file: { name: "clients.csv", mimeType: "text/csv", buffer: Buffer.alloc(maxFileBytes + 1, "a") },
          refusal:
            "clients.csv is larger than 512 KB, more than 500 clients need. Split it into smaller files.",
        },
      ]) {
        await importPage.chooseThroughButton(file);
        await expect(importPage.refusal).toHaveText(refusal);
        await expect(importPage.file).toHaveCount(0);
      }
      await capture("import-clients-refusal", importPage.chooser);

      await importPage.choose(
        clientsCsv(
          "clients.csv",
          Array.from({ length: 501 }, (_, index) => registeredLine(`Client ${index + 1}`)),
        ),
      );
      await expect(importPage.problems.getByRole("listitem")).toHaveText([
        "The file holds 501 clients, and an import takes at most 500. Split it into smaller files.",
      ]);

      await importPage.choose(
        csvFile("clients.csv", ["Kind of client,Legal name,Address line 1,Town", "Registered,A,B,C"]),
      );
      await expect(importPage.problems.getByRole("listitem")).toHaveText([
        'Line 1: "Town" is not a column the import knows; delete the column, or give it a name of the sample file.',
        "Line 1: the header line names no City column.",
      ]);
      await expect(importPage.importButton).toHaveCount(0);
    },
  );

  for (const theme of themes) {
    test.describe(theme, () => {
      test.use({ theme });

      test("tells every mistake of a file with its line and column, and adds none of its clients", async ({
        page,
        api,
        capture,
      }) => {
        test.slow();
        const importPage = new ImportClientsPage(page);
        const prefix = uniquePrefix("clients");
        const [taken, fresh] = [uniqueGstin("27"), uniqueGstin("29")];
        try {
          const known = await addClient(api, registeredClient(`${prefix} Known`, { gstin: taken }));
          await importPage.goto();
          await importPage.choose(
            clientsCsv("clients.csv", [
              registeredLine(`${prefix} Known by another name`, {
                "GST number": taken,
                "Address line 1": "14 Residency Road\nThird floor",
              }),
              registeredLine(`${prefix} New`, { "GST number": fresh }),
              registeredLine(`${prefix} No State`, { "GST number": uniqueGstin("72") }),
              registeredLine(`${prefix} Firm`, {
                "Kind of client": "Firm",
                "Email for invoices": "accounts",
              }),
              {
                "Kind of client": "Unregistered",
                "Legal name": `${prefix} Person`,
                "Address line 1": "7 Marine Drive",
                City: "Mumbai",
                State: "Bombay",
                "PIN or postal code": "040002",
              },
              {
                "Kind of client": "Overseas",
                "Legal name": `${prefix} Abroad`,
                "Address line 1": "500 Market Street",
                City: "San Francisco",
                Currency: "XYZ",
                TAN: "BLRA12345B",
              },
              registeredLine(`${prefix} Twice`, { "GST number": fresh }),
            ]),
          );

          await expect(importPage.status).toHaveText(
            "clients.csv has 9 problems, so it cannot be imported yet. Correct them in the file, then choose it again.",
          );
          await expect(
            importPage.problems.getByRole("heading", { name: "Problems in the file", level: 3 }),
          ).toBeVisible();
          await expect(importPage.problems.getByRole("listitem")).toHaveText([
            "Line 4, GST number: The first two digits of the GSTIN are the GST code of no State or Union Territory today.",
            'Line 5, Kind of client: "Firm" is no kind of client. Write Registered, Unregistered, SEZ or Overseas.',
            "Line 5, Email for invoices: Enter one email address, such as accounts@example.com.",
            'Line 6, State: "Bombay" is no State or Union Territory today. Write its name or its GST code, such as Maharashtra or 27.',
            "Line 6, PIN or postal code: Enter a 6-digit PIN code that does not start with 0.",
            "Line 7, Country: Write the country.",
            'Line 7, Currency: "XYZ" is no currency the ERP knows. Write its three-letter code, such as USD.',
            "Line 7, TAN: Leave this empty for a client outside India.",
            "Line 8, GST number: Line 3 has the same GST number.",
          ]);
          await expect(importPage.added.getByRole("cell").first()).toHaveText("3");
          await expect(importPage.added.getByRole("row")).toHaveCount(2);
          await expect(importPage.known.getByRole("cell")).toHaveText(["2", taken, `${prefix} Known`]);
          await expect(importPage.importButton).toHaveCount(0);
          await capture("import-clients-problems", importPage.file);
          expect(await findClients(api, prefix), "the clients after the check").toEqual([known]);
        } finally {
          await removeClients(api, prefix);
        }
      });

      test("adds a client of every kind together, leaves the one that is there and finds nothing new the second time", async ({
        page,
        api,
        person,
        capture,
      }) => {
        test.slow();
        const shell = new AppShell(page);
        const listPage = new ClientsPage(page);
        const importPage = new ImportClientsPage(page);
        const clientPage = new ClientPage(page);
        const taxes = new ClientTaxes(page);
        const prefix = uniquePrefix("clients");
        const business = `${prefix} Private Limited`;
        const [taken, registeredIn29, zoneIn24] = [uniqueGstin("27"), uniqueGstin("29"), uniqueGstin("24")];
        const thereAlready = registeredLine(`${prefix} Known by another name`, { "GST number": taken });
        const registered = registeredLine(business, {
          "GST number": registeredIn29,
          "Trade name": "Residency Works, Bengaluru",
          "Address line 2": "Third floor",
          State: "Karnataka",
          "PIN or postal code": "560 025",
          Country: "India",
          "Email for invoices": "accounts@example.com",
          Phone: "080 2222 3333",
          Currency: "INR",
          "Payment due, in days": "45",
          TAN: "BLRA12345B",
          "Tax held back (TDS)": "Technical services",
        });
        const zone = registeredLine(`${prefix} Zone`, {
          "Kind of client": "SEZ",
          "GST number": zoneIn24.toLowerCase(),
          City: "Gandhidham",
          "PIN or postal code": "370230",
          "Payment due, in days": "0",
        });
        try {
          const known = await addClient(api, registeredClient(`${prefix} Known`, { gstin: taken }));
          await listPage.goto(`?search=${prefix}`);
          await listPage.waitUntilInteractive();
          await listPage.importLink.click();
          await expect(importPage.heading).toBeVisible();
          await importPage.waitUntilInteractive();
          await importPage.choose(
            clientsCsv("clients.csv", [
              thereAlready,
              registered,
              {
                "Kind of client": "Unregistered",
                "Legal name": `${prefix} Person`,
                "Address line 1": "7 Marine Drive",
                City: "Mumbai",
                State: "27",
                "PIN or postal code": "400002",
              },
              zone,
              {
                "Kind of client": "Overseas",
                "Legal name": `${prefix} Abroad`,
                "Address line 1": "12 Unter den Linden",
                City: "Berlin",
                "PIN or postal code": "10117",
                Country: "Germany",
                Currency: "eur",
                "Payment due, in days": "1",
              },
            ]),
          );

          await expect(importPage.status).toHaveText(
            "clients.csv holds 4 new clients. 1 is there already and stays as it is.",
          );
          await expect(importPage.problems).toHaveCount(0);
          await expect(importPage.added.getByRole("table")).toMatchAriaSnapshot(`
            - table "New clients":
              - rowgroup:
                - row:
                  - columnheader "Line"
                  - columnheader "Name"
                  - columnheader "Kind"
                  - columnheader "GST number"
                  - columnheader "State or country"
                  - columnheader "Payment due"
              - rowgroup:
                - row:
                  - cell "3"
                  - cell "${business}"
                  - cell "In India, with a GST number"
                  - cell "${registeredIn29}"
                  - cell "Karnataka"
                  - cell "45 days"
                - row:
                  - cell "4"
                  - cell "${prefix} Person"
                  - cell "In India, no GST number"
                  - cell "—"
                  - cell "Maharashtra"
                  - cell "30 days"
                - row:
                  - cell "5"
                  - cell "${prefix} Zone"
                  - cell "SEZ unit or developer"
                  - cell "${zoneIn24}"
                  - cell "Gujarat"
                  - cell "On the invoice date"
                - row:
                  - cell "6"
                  - cell "${prefix} Abroad"
                  - cell "Outside India"
                  - cell "—"
                  - cell "Germany"
                  - cell "1 day"
          `);
          await expect(importPage.known.getByRole("table")).toMatchAriaSnapshot(`
            - table "There already":
              - rowgroup:
                - row:
                  - columnheader "Line"
                  - columnheader "GST number"
                  - columnheader "Name in the ERP"
              - rowgroup:
                - row:
                  - cell "2"
                  - cell "${taken}"
                  - cell "${prefix} Known"
          `);
          await expect(importPage.note).toHaveText(withoutGstNumber);
          await expect(importPage.importButton).toHaveText("Add 4 clients");
          await expect(importPage.importButton).toHaveAccessibleDescription(withoutGstNumber);
          await capture("import-clients-ready", importPage.file);

          await importPage.importButton.click();
          await expect(importPage.outcome).toBeFocused();
          await expect(importPage.outcome).toContainText(
            "Added 4 clients. 1 was there already and was left as it was.",
          );
          await expect(importPage.note).toHaveCount(0);
          await expect(importPage.importButton).toHaveCount(0);
          await capture("import-clients-added", importPage.file);

          await importPage.choose(clientsCsv("clients.csv", [thereAlready, registered, zone]));
          await expect(importPage.status).toHaveText(nothingNew);
          await expect(importPage.outcome).toHaveCount(0);
          await expect(importPage.added).toHaveCount(0);
          await expect(importPage.known.getByRole("row")).toHaveCount(4);
          await expect(importPage.importButton).toHaveCount(0);
          await capture("import-clients-nothing-new", importPage.file);

          const clients = await findClients(api, prefix);
          expect(clients, "the clients after both files").toHaveLength(5);
          expect(
            clients.find(({ id }) => id === known.id),
            "the client that was there already",
          ).toEqual(known);

          await page.goBack();
          await expect(listPage.list.status, "the list the import was opened from").toContainText(
            "Showing all 5 clients.",
          );
          await listPage.nameLink(business).click();
          await expect(clientPage.heading).toHaveText(business);
          await expect(clientPage.details).toMatchAriaSnapshot(`
            - heading "Who the client is" [level=2]
            - term: Kind of client
            - definition: In India, with a GST number
            - term: GST number
            - definition: "${registeredIn29}"
            - term: Legal name
            - definition: ${business}
            - term: Trade name
            - definition: Residency Works, Bengaluru
            - heading "Address for invoices" [level=2]
            - term: Address
            - definition: 14 Residency Road Third floor Bengaluru 560025
            - term: State
            - definition: Karnataka
            - heading "Contact" [level=2]
            - term: Email for invoices
            - definition: accounts@example.com
            - term: Phone
            - definition: "+918022223333"
            - heading "Invoices and payment" [level=2]
            - term: Currency
            - definition: Rupees (INR)
            - term: Payment due
            - definition: 45 days after the invoice date
            - term: TAN
            - definition: BLRA12345B
          `);
          await expect(taxes.chosen).toHaveText(/^Technical services, /);
          await expect(clientPage.history.getByTestId("audit-change-summary")).toHaveText([
            `${person?.name ?? ""} created the client ${business}.`,
          ]);
          await shell.waitUntilLoaded();

          await clientPage.goto(idOf(clients, `${prefix} Abroad`));
          await expect(clientPage.detail("Country")).toHaveText("Germany");
          await expect(clientPage.detail("Currency")).toHaveText("EUR");
          await expect(clientPage.detail("Payment due")).toHaveText("1 day after the invoice date");
        } finally {
          await removeClients(api, prefix);
        }
      });
    });
  }

  test("tells only of the file chosen last when another one is still being checked", async ({ page }) => {
    const importPage = new ImportClientsPage(page);
    await importPage.goto();
    const told = await importPage.statusTexts();
    const release = await holdServerFunctionCalls(page, importClientsPath);

    await importPage.choose(clientsCsv("first.csv", [registeredLine("First"), registeredLine("Another")]));
    await expect(importPage.status).toHaveText("Reading first.csv…");
    await importPage.choose(clientsCsv("second.csv", [registeredLine("Second")]));
    await expect(importPage.status).toHaveText("Reading second.csv…");
    release();

    await expect(importPage.status).toHaveText("second.csv holds 1 new client.");
    expect(await told.jsonValue(), "what the page told of the two files").toEqual([
      "Reading first.csv…",
      "Reading second.csv…",
      "second.csv holds 1 new client.",
    ]);
    await expect(importPage.added.getByRole("row")).toHaveCount(2);
  });

  test.describe("when a file does not reach the web server", () => {
    // Chromium logs the provoked failure; WebKit and Firefox do not.
    test.use({ expectedConsoleError: /^Failed to load resource: net::ERR_CONNECTION_RESET$/ });

    test("says why it could not be checked and checks it once the server answers again", async ({ page }) => {
      const importPage = new ImportClientsPage(page);
      const file = clientsCsv("clients.csv", [registeredLine("Sent twice")]);
      const pattern = `**${importClientsPath}`;
      await importPage.goto();
      await page.route(pattern, (route) =>
        isServerFunctionCall(route.request(), importClientsPath)
          ? route.abort("connectionreset")
          : route.fallback(),
      );
      await importPage.choose(file);
      await expect(importPage.refusal).toHaveText(
        "clients.csv could not be checked. The ERP service did not respond. Try again.",
      );
      await expect(importPage.file).toHaveCount(0);
      await page.unroute(pattern);

      await importPage.choose(file);
      await expect(importPage.status).toHaveText("clients.csv holds 1 new client.");
      await expect(importPage.refusal).toHaveCount(0);
    });
  });

  test("counts a client someone added after the file was checked as there already", async ({ page, api }) => {
    const importPage = new ImportClientsPage(page);
    const prefix = uniquePrefix("clients");
    const gstin = uniqueGstin("29");
    try {
      await importPage.goto();
      await importPage.choose(
        clientsCsv("clients.csv", [
          registeredLine(`${prefix} From the file`, { "GST number": gstin }),
          registeredLine(`${prefix} New`),
        ]),
      );
      await expect(importPage.importButton).toHaveText("Add 2 clients");
      const meanwhile = await addClient(api, registeredClient(`${prefix} By hand`, { gstin }));

      await importPage.importButton.click();
      await expect(importPage.outcome).toContainText(
        "Added 1 client. 1 was there already and was left as it was.",
      );
      const clients = await findClients(api, prefix);
      expect(clients.map(({ legalName }) => legalName).sort()).toEqual([
        `${prefix} By hand`,
        `${prefix} New`,
      ]);
      expect(clients.find(({ id }) => id === meanwhile.id)).toEqual(meanwhile);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("adds clients with the keyboard alone and leads to the list of clients", async ({
    page,
    api,
    browserName,
  }) => {
    const importPage = new ImportClientsPage(page);
    const listPage = new ClientsPage(page);
    const prefix = uniquePrefix("clients");
    const file = clientsCsv("clients.csv", [registeredLine(`${prefix} Private Limited`)]);
    const press = (key: string) => page.keyboard.press(key);
    try {
      // Added together with the key press, the listener can come too late for the dialog.
      page.on("filechooser", (chooser) => void chooser.setFiles(file));

      await importPage.goto();
      await importPage.template.focus();
      await press("Tab");
      await expect(importPage.chooseFile).toBeFocused();
      await press("Enter");
      await expect(importPage.status).toHaveText("clients.csv holds 1 new client.");
      await expect(importPage.chooseFile).toBeFocused();
      await press("Tab");
      await expect(importPage.added).toBeFocused();
      await press("Tab");
      await expect(importPage.importButton).toBeFocused();

      const release = await holdServerFunctionCalls(page, importClientsPath);
      await press("Enter");
      await expect(importPage.importButton).toHaveAttribute("aria-busy", "true");
      await expect(importPage.chooseFile, "another file while this one is being saved").toBeDisabled();
      release();
      await expect(importPage.outcome).toBeFocused();
      await expect(importPage.chooseFile).toBeEnabled();
      await expect(importPage.outcome).toContainText("Added 1 client.");
      // WebKit leaves links out of the Tab order unless Safari's "Press Tab to highlight each item" is on.
      if (browserName === "webkit") await importPage.outcomeLink.focus();
      else await press("Tab");
      await expect(importPage.outcomeLink).toBeFocused();
      await press("Enter");
      await expect(page).toHaveURL((url) => url.pathname === clientsPath);
      await expect(listPage.heading).toBeVisible();
      expect(await findClients(api, prefix), "the clients of the file").toHaveLength(1);
    } finally {
      await removeClients(api, prefix);
    }
  });

  test("checks and adds 500 clients of one file together", async ({ page, api }) => {
    test.slow();
    const importPage = new ImportClientsPage(page);
    const prefix = uniquePrefix("clients");
    try {
      await importPage.goto();
      await importPage.choose(
        clientsCsv(
          "clients.csv",
          Array.from({ length: 500 }, (_, index) => registeredLine(`${prefix} ${index + 1}`)),
        ),
      );
      await expect(importPage.status).toHaveText("clients.csv holds 500 new clients.", { timeout: 30_000 });
      await importPage.importButton.click();
      await expect(importPage.outcome).toContainText("Added 500 clients.", { timeout: 30_000 });

      const query = new URLSearchParams({ filter: `text:contains:${prefix}`, pageSize: "1" });
      const response = await api.get(`${clientsApi}?${query.toString()}`);
      expect(response.status()).toBe(200);
      expect(await response.json(), "the clients of the file").toMatchObject({ totalCount: 500 });
    } finally {
      await removeClients(api, prefix);
    }
  });
});
