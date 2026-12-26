# Finance / Core

The company's own GST registration: its GST number, which gives its State, and its letter of undertaking (LUT) for each financial year, under which invoices to Special Economic Zones and to clients outside India go without IGST. The Finance role and administrators enter and change both; the Manager role reads them.

| Aspect | Value |
|---|---|
| Assembly | `Dewiride.Erp.Modules.Finance.Core` |
| Schema | `finance_core` (`CoreDbContext`): `GstRegistrations` (at most one row, whose id is fixed (`GstRegistration.CompanyId`), because the ERP serves one company; versioned and audited) and `LettersOfUndertaking` (each of the registration and of one financial year, kept as its label such as `2026-27`; one letter a year; versioned and audited, and deleted for good) |
| Route group | `/api/finance/core/gst-registration`: `GET`, `POST` (the first number), `PUT` (another number, with `version`), `POST /letters-of-undertaking` (the letter of a year), `PUT /letters-of-undertaking/{financialYear}` (another number of the letter, with its `version`) and `DELETE /letters-of-undertaking/{financialYear}`; both `POST` routes take an `Idempotency-Key`, and every save answers the registration read again |
| Feature flag | `Erp.Modules.Finance.Core` |
| Permissions | `finance.core.gst-registration.read` (the `GET` route), held by Finance and Manager, and `finance.core.gst-registration.change` (the other five), held by Finance; Administrator holds both (declared in `CorePermissions`, [ADR-0041](../../../../docs/adr/0041-roles-and-permissions.md)); anyone else answers 403 `request.forbidden` |
| Rules | `GstRegistration`: a GSTIN by its form alone, read with or without the spaces and hyphens people write it with, whose first two digits are the GST code of a State or Union Territory in force today (`IIndianStates` of `Platform/ReferenceData`). `LetterOfUndertaking`: a financial year from 2017-18, the first of GST, to the one after the current year, because the GST portal takes a letter before its year begins, and a number of at most 50 letters, digits, slashes and hyphens, kept in capitals without spaces. A letter needs the company's GSTIN first |
| Answers | `GstRegistrationResponse`: the GSTIN with its State and version, all null while no number is entered, the current financial year, and the letters, the newest year first, each with its version. A broken rule answers 400 `gst-registration.*` or `letter-of-undertaking.*` keyed by its field, a missing value or one over its length 400 `request.invalid`, a letter without the company's GSTIN 409 `letter-of-undertaking.no-registration`, a change before the number is entered 404 `gst-registration.not-found`, a year without a letter 404 `letter-of-undertaking.not-found`, and an outdated version, or entering what is entered already, 409 `concurrency.conflict` |
| Change records | every change is a row of `audit.ChangeRecords` under the key `finance.core.gst-registrations` or `finance.core.letters-of-undertaking` (`RecordChangesAs` in the entity configurations), a letter's filed under the registration (`FileChangesUnder`) ([ADR-0043](../../../../docs/adr/0043-change-records-and-the-append-only-audit-schema.md)) |
| Names for the history | `GstRegistrationRecordNames` (`Integration/`) names the registration by its GSTIN and a letter by its financial year; a deleted letter has no row to name it by |
| Contract | `CorePermissions`, `ICompanyGst` with `CompanyGst` |
| Events | none |

## What other modules ask

`ICompanyGst.FindAsync(on)` answers the company's GSTIN, the code of its State and the number of the LUT for the financial year of the date, or null while no GSTIN is entered. `Clients/Core` works out from it which GST an invoice to a client carries ([ADR-0076](../../../../docs/adr/0076-taxes-of-a-client-worked-out-on-each-reading-from-the-companys-gst-registration-the-clients-place-and-the-statutory-store.md)).

An LUT belongs to one GSTIN. The letters stay when the number is changed, because a corrected digit keeps them valid, and the dialog that changes it says that each one given for the old number has to be changed or deleted.
