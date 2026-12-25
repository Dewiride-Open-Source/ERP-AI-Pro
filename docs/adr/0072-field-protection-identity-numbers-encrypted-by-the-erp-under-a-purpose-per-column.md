# ADR-0072: Field protection: identity numbers encrypted by the ERP under a purpose per column

Status: accepted
Date: 2026-12-25

## Context

- **The roadmap item** `enterprise-edition-encrypted-identity-numbers` asks that PAN, Aadhaar and bank account numbers are encrypted before they are saved, in every edition, before the first feature that keeps one.
- **Owner decision (2026-12-25).** Whoever opens the database, with every right on it, must not be able to read such a number. Encryption at rest (Azure SQL's transparent data encryption) does not give that: the database decrypts for anyone who may query it.
- **A value leaves more traces than its column.** The change records keep every value before and after a change (ADR-0043), and the idempotency table keeps the answer of each create request for a day (ADR-0016). Encrypting the column alone would leave the number readable beside it.
- **The attachments already have the key handling** (ADR-0022): a key of the shape `<key id>:<32 random bytes in base64>` from Key Vault through App Configuration, with retired keys for reading.

## Decision

- **The ERP encrypts, not the database.** `BuildingBlocks.Encryption` holds `IFieldProtector`, which turns a value into bytes and back with AES-256-GCM and a random nonce, so the same number is stored differently every time.
- **The stored value names its format, its key and nothing else**: version (1 byte, 1), key id length `n` (1 byte), key id (`n` ASCII bytes), nonce (12), tag (16), ciphertext. Everything before the nonce, followed by the purpose, is authenticated as associated data. The value's length can be told from the ciphertext's.
- **Every protected column has a purpose**, `<domain>.<module>.<feature>.<property>`, unique, and part of what authenticates each value. A value copied into another column does not open there. The purpose follows no renamed class or column and never changes once a value is stored under it, because a property opens under one purpose and only the API has the key, so no migration can protect the values again.
- **A property is protected in one line of its entity configuration**, `Property(p => p.Pan).HasMaxLength(10).IsProtected("<purpose>")`. `ModuleDbContext` then stores it as `varbinary` through a value converter, which a convention sets once everything is configured (`FieldProtectionConvention`), so the place of the line does not matter. It refuses, when the model is built, a property that is not a string, belongs to a complex type, has no maximum length, is part of a key, a foreign key or an index, or is a concurrency token.
- **The context is given the protector in its constructor**, and the protector is part of the key of EF Core's model cache, because a converter lives in the model. A context that maps a protected property and passes none is refused.
- **A query that would compare a protected property is refused** before it is compiled (`ProtectedPropertyQueryGuard`), because the database would compare ciphertexts and find nothing instead of failing. Reading the property whole in the last projection and comparing it with null work. A query filter is checked when the model is built, because EF Core adds filters after the guard has seen the query.
- **The change records say that there was a value, never which**: the kind `withheld` with the word `withheld` before and after, or null where the property was empty.
- **The stored replies are protected whole**, the body and the fingerprint of the request, under purposes of their own that end in the actor and the key of the row, so a reply copied into another person's row does not open. The fingerprint is a plain SHA-256 of the request, from which a ten-character number could be found by trying them all.
- **A key of its own**, `Erp:Platform:FieldProtection:EncryptionKey`, apart from the attachments' key, one per environment in its Key Vault. `KeyRing` and the parsing of keys moved from the attachments into `BuildingBlocks.Encryption`, which both use. A rotation lists the former key in `RetiredEncryptionKeys`; a value stays under the key that wrote it until the value itself changes, because saving a record writes only what changed.
- **Only the API needs the key.** `FieldProtectionStartupCheck` protects and opens a probe when the API starts and stops the start otherwise. The migrator and `dotnet ef` build the same models and read no key.
- **An architecture rule asks for it.** A property whose name says PAN, Aadhaar or account number and that is stored as text or as a number fails the build (`FieldProtectionRules`), as do a purpose used twice and one outside its module's permission prefix.
- **The migration `ProtectStoredReplies` deletes the stored replies**, in both directions, because each form of the row is unreadable to the other. They live a day at most.

## Options rejected

- **Always Encrypted of SQL Server**: the driver would need the right to use the column keys, every connection `Column Encryption Setting=enabled`, each database its own key metadata, and text columns a binary collation. It covers neither the change records nor the stored replies, whose values are inside other text, and its randomized encryption allows no more in a query than this decision does.
- **ASP.NET Core Data Protection**: its documentation says it is not primarily intended for the indefinite persistence of confidential payloads; its keys roll every 90 days and live in the server's key ring, so a lost volume would lose every number.
- **Deterministic encryption or a hash beside the value**, which would allow a search by the whole number: equal numbers would show as equal, and a hash of a PAN or an Aadhaar number can be reversed by trying them all. The first feature that must find a record by such a number decides how, with a keyed index if it needs one.
- **One key for files and values**: a rotation or a leak of one would be both.
- **A type of its own for a protected value** in the domain: the domain would carry a storage concern, and the rule on names already catches a property that is forgotten.

## Consequences

- **Nothing in the database can be searched, sorted or made unique by a protected number.** A feature that needs it reads the values and works in memory.
- **A value moved between two rows of the same column still opens**, because binding the row too would tie every value to an id that the property's configuration does not know. Whoever may write to the database and also sign in can therefore copy a person's number into a record the ERP shows them, or give themselves a role, so the right to write to the database counts as the right to read these numbers.
- **A GST number holds a PAN.** Characters 3 to 12 of a GSTIN are its holder's PAN, or the TAN of a holder registered by it (CGST Rule 10(1)), and the Community edition keeps GST numbers readable and searchable (owner decision of 2026-12-25), so there the PAN of a registered client or vendor can still be read inside that number, whatever a column of its own hides.
- **A rotation protects nothing again.** What was saved under an exposed key stays open to whoever holds that key and a copy of the database. Closing that takes a step that opens every value and saves it under the current key, which comes with the first record that keeps such a number.
- **Losing every copy of a key loses what it protected.** Soft delete and purge protection on the vault guard against that; a backup of the database is worth nothing without the key.
- **The key is in the memory of the API**, so whoever takes over that process reads every number, and so does whoever may read the vault.
- **A key protects up to 2^32 values**, the limit NIST SP 800-38D sets for random nonces of 96 bits, far beyond what one company saves; a rotation starts the count anew.
- **While a deployment runs, the former API still answers** after the migrator has deleted the stored replies and may store some in the clear form. The new API cannot open them and answers a repeat of such a request with 500 until the row expires within a day; the request itself ran once.
- **Members of a complex type and values other than strings** cannot be protected yet and are refused; the first feature that needs one extends `IsProtected`.
