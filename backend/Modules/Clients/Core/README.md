# Clients / Core

Whoever the company invoices, one record per GSTIN: the kind of client, its names and tax numbers, the address and contact its invoices use, and its currency and payment terms. The Finance role and administrators add, change and delete clients and make one inactive or active again; the Manager role reads them.

| Aspect | Value |
|---|---|
| Assembly | `Dewiride.Erp.Modules.Clients.Core` |
| Schema | `clients_core` (`CoreDbContext`): `Clients` (soft-deletable, versioned and audited; indexed by legal name; the GSTIN unique among the clients that are not deleted, so the GSTIN of a client deleted by mistake can be recorded again) |
| Route group | `/api/clients/core`: `GET /clients` (paged: `page`, `pageSize`, `sort` on `legalName` (the default), `kind`, `gstin`, `paymentDays` and `status`, the id breaking ties, `filter` on `text` with `contains` (the legal name, the trade name or the GSTIN) and on `kind` and `status` with `eq`, `ne` and `in`), `GET /clients/{id}`, `POST /clients` (with `Idempotency-Key`), `PUT /clients/{id}` and `PUT /clients/{id}/status` (each with the client's `version`) and `DELETE /clients/{id}` |
| Feature flag | `Erp.Modules.Clients.Core` |
| Permissions | `clients.core.clients.read` (both `GET` routes), held by Finance and Manager; `clients.core.clients.create` (add) and `clients.core.clients.change` (change, make inactive or active, delete), held by Finance; Administrator holds all three (declared in `CorePermissions`, [ADR-0041](../../../../docs/adr/0041-roles-and-permissions.md)); anyone else answers 403 `request.forbidden` |
| Kinds | `registered` (a business in India with a GSTIN), `unregistered` (a client in India without one), `specialEconomicZone` (a unit or developer of a Special Economic Zone, which has a GSTIN) and `overseas`; a value that another kind has is refused, never dropped |
| Rules | `ClientProfile`: a GSTIN for the two kinds that have one, by its form alone, and its first two digits as the State; for a client in India a State or Union Territory in force today, a PIN code of six digits, India and rupees, and a TAN when it gave one; for a client outside India a country other than India, any ISO 4217 currency and a postal code when it has one; names, lines of the address and the city of at most 100 characters, the most the Invoice Registration Portal takes; payment due 0 to 365 days after the invoice date. `ClientProfiles` asks `IIndianStates` and `ICountries` of `Platform/ReferenceData` whether the codes exist and looks for another client with the GSTIN |
| Answers | `ClientResponse` (every value above with the State's and the country's name, the status and the version); a value that breaks a rule answers 400 `client.*` keyed by its field, a GSTIN that another client has 409 `client.gstin-taken` naming that client, an outdated version 409 `concurrency.conflict`, and an id no client has 404 `client.not-found` |
| Change records | every change is a row of `audit.ChangeRecords` under the key `clients.core.clients` (`RecordChangesAs` in `ClientConfiguration`), named by `ClientRecordNames` (`Integration/`) with the legal name, a deleted client's included ([ADR-0043](../../../../docs/adr/0043-change-records-and-the-append-only-audit-schema.md)) |
| Contract | `CorePermissions`, `ClientKind`, `ClientStatus` |
| Events | none |

A company registered in two States is two clients, one per GSTIN, because a tax invoice carries the name, address and GSTIN of its registered recipient (CGST Rule 46(d)). An inactive client is one the company does no more work for: it keeps its details and its place in the list.
