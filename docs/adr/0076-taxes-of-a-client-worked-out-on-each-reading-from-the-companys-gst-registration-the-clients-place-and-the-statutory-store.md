# ADR-0076: Taxes of a client: worked out on each reading, from the company's GST registration, the client's place and the statutory store

Status: accepted
Date: 2026-12-27

## Context

- **An invoice needs the answer before invoices exist.** Which GST an invoice to a client carries, and how much of its payment the client keeps back, is asked first on the client's page and next by the quotes and invoices of the finance phases. One module has to give one answer.
- **The GST follows two places.** For services it is the State of a registered client, or the State of the address on record of any other in India, against the State of the supplier: CGST with SGST or UTGST within one State, IGST across two (IGST Act, 2017, sections 7(3), 8(2) and 12(2)). A supply to a Special Economic Zone unit or developer is always inter-State (section 7(5)(b)), and one to a client outside India has its place of supply abroad (sections 7(5)(a) and 13(2)). Both are zero-rated: without IGST under a letter of undertaking (LUT), otherwise with IGST that is claimed back (section 16; CGST Rules, rule 96A).
- **The company's own GSTIN and LUT were nowhere.** They belong to the company profile, which the roadmap has in the Finance Core phase (`finance-core-company-profile`), before the first invoice, while the page of a client needs the company's State and its LUT now.
- **An LUT is given for a financial year** on the GST portal in FORM GST RFD-11, and its acknowledgement with a reference number (ARN) counts as its acceptance (Circular 40/14/2018-GST).
- **State tax or Union territory tax**: the CGST Act counts a Union Territory with a Legislature as a State (section 2(103)); only the others levy UTGST (section 2(114) and (115)).
- **Tax deducted at source (TDS) depends on what the client takes the work for.** Section 393(1) of the Income-tax Act, 2025 has 2 % for technical and 10 % for professional services in one entry, and 1 % or 2 % for work under a contract, by whether the contractor is an individual or a Hindu undivided family. The rates, provisions and limits stand in the statutory store as dated rows ([ADR-0064](0064-statutory-datasets-tds-under-the-income-tax-act-2025-company-tax-and-depreciation.md)). The client decides under which entry it deducts, so the ERP can only record what the client does.

## Decision

- **A module `Finance/Core` holds the company's GST registration**: one row with the GSTIN, whose first two digits give the State, and one LUT for each financial year. Finance and administrators change it, managers read it. Other modules read it through `ICompanyGst.FindAsync(on)`, which answers for a date, because an LUT holds for one year.
- **`Clients/Core` answers the taxes of a client** through `IClientTaxes.FindAsync(clientId, on)`, the two routes and the card on the client's page. The rule is one pure function, `ServiceSupply.ChargeOn`, proven by a table of every kind of client against every kind of supplier.
- **Nothing that can be worked out is stored.** The treatment, the rate, the provision and the limits are read again for the date of each question, so a new rate, an LUT entered late or a client that moves needs no correction of any record. An invoice will keep its own copy of the answer when it is issued.
- **One thing is chosen per client, `ClientTaxDeduction`**: technical services, professional services, work under a contract, or nothing. It is null until somebody chooses, which is another answer than "nothing", and a client outside India never has one.
- **The rate of work under a contract follows the company's own PAN**: the fourth character inside its GSTIN tells an individual (`P`) or a family (`H`). Until the GSTIN is entered the company counts as neither.
- **A missing LUT is told, never guessed**: the answer is IGST with `LetterOfUndertakingMissing`, and the page says what entering the letter changes.
- **What the ERP does not know it says so**: the GST part is null without the company's GSTIN, or on a date on which the code of its State was not in force, and on a date before the first rates the ERP holds the deduction has no rate, provision or limits.

## Options rejected

- **The company's GSTIN as an application setting**: it would be changed by whoever runs the server instead of by Finance, without a history, and an LUT is a dated record, not a setting.
- **Waiting for the company profile** (`finance-core-company-profile`): the page of a client would say nothing about GST until then. The profile widens this module instead of starting another.
- **A tax profile stored with the client** (treatment, rate, limits): every part of it changes without the client changing, so it would be a copy that goes wrong on a date nobody notices.
- **Guessing the deduction from the client's contracts or from the kind of work**: the client chooses the entry of the law it deducts under, and a wrong guess hides that nobody asked.
- **Taking the treatment from the client's kind alone**: the State of the company can change, and an LUT ends every 31 March.
- **A blocked invoice while the LUT is missing**: the law allows the supply with IGST, and a late LUT can be condoned (Circular 125/44/2019-GST, paragraph 44).

## Consequences

- **Invoices, quotes and receivables ask `IClientTaxes`** with the date of the document and keep what it answered. Services whose place of supply follows something else, such as land, an event or a transport (IGST Act, sections 12(3) to (14) and 13(3) to (13)), are told apart by the line of the invoice, not by its client.
- **`Clients/Core` references the contracts of `Finance/Core` and `Compliance/StatutoryParameters`** beside those it already had; `Finance/Core` references none of the clients'.
- **`IndianStateKind` tells a Union Territory with a Legislature apart** (`unionTerritoryWithLegislature`: Delhi, Puducherry, Jammu and Kashmir), which carries State tax.
- **A client that becomes one outside India forgets its deduction**, and choosing one for such a client is refused.
- **When the company's GSTIN changes, its LUTs stay**, because a corrected digit keeps them valid; the dialog says that each one given for the old number has to be changed or deleted.
- **A company registered in several States** has one row here; more registrations come with the company profile.
- **A company that is itself a Special Economic Zone unit or developer** supplies every client across States (IGST Act, section 7(5)(b)). The registration does not say so, and the answer is that of a company outside the zones.
- **Browser tests that change the one registration share a Playwright lock**, `company-gst`, so no two of them run at the same time.
