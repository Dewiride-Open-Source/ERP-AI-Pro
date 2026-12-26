# Field protection

PAN, Aadhaar and bank account numbers are encrypted by the ERP before they are saved, so nobody who opens the database can read one in the column that keeps it ([ADR-0072](../adr/0072-field-protection-identity-numbers-encrypted-by-the-erp-under-a-purpose-per-column.md)). No product record keeps such a number in a column of its own yet; the example the tests use is `SamplePayee` of the building blocks' integration tests.

## Protecting a property

1. Give the property a maximum length and a purpose in its entity configuration:

   ```csharp
   builder.Property(p => p.Pan).HasMaxLength(10).IsProtected("hr.core.employees.pan");
   ```

2. Take the protector in the context's constructor and pass it on:

   ```csharp
   internal sealed class HrDbContext(DbContextOptions<HrDbContext> options, IFieldProtector protector) : ModuleDbContext(options, SchemaName, protector)
   ```

3. Add the migration. The column is `varbinary` of three bytes a character and 62 more, `varbinary(92)` for a PAN, whatever `HasColumnType`, `IsFixedLength` and `IsUnicode` say about the text.

The purpose is `<domain>.<module>.<feature>.<property>`, lower-case kebab segments under the module's permission prefix, and names one column only. It is part of what authenticates every stored value, so it stays when a class or column is renamed and never changes once a value is stored under it: a property opens under one purpose, and SQL has no key. A column that needs another purpose is a new property under that purpose: a migration adds its column, and a [code migration](../guides/migrations.md#a-change-that-needs-the-program) fills it from the former one and drops that, in a migrator program that names the key's settings among its secrets.

The property is an ordinary `string?` of an entity in the domain and in handlers; a member of a complex type cannot be protected yet. Validate the number before it is saved, and mask it in every answer that does not have to show it whole.

## What is refused

| Where | What | When |
|---|---|---|
| Entity configuration | a property that is not a string, belongs to a complex type, has no maximum length, is part of a key, a foreign key or an index, or is a concurrency token; a purpose that is not four kebab segments; a context that passes no protector; a query filter that compares the property | the model is built |
| Queries | the property in a filter, an order, a group, a join key, `Distinct`, an aggregate or a computed value, or in a condition (`? :`) whose other branch is not null | the query is compiled, with a message naming the property (`ProtectedPropertyQueryGuard`) |
| Architecture tests | a property named after a PAN, an Aadhaar or an account number that is stored as text or as a number; a purpose used twice or outside its module's prefix (`FieldProtectionRules`) | the build |

A query may read the property whole in its last projection, page and count what it read, and ask whether it is null. Anything else is done in memory with the values read.

## Where else a value could be read

| Place | What it holds |
|---|---|
| Change records and the API's answer | the kind `withheld` and the word `withheld`, or null where the property was empty: that a number was set, changed or removed, never which. The exported file holds the word alone, and the audit trail page shows "Not shown", or "Not set" where the property was empty |
| Stored replies of create requests (`platform_idempotency.IdempotencyKeys`) | the body and the request's fingerprint, both protected under purposes of their own, which end in the actor and the key of the row |
| GST numbers | the PAN of their holder, or the TAN of one registered by it, characters 3 to 12 of a GSTIN (CGST Rule 10(1)); the Community edition keeps GST numbers readable, so protecting a PAN hides nothing where the GST number stands beside it |
| Logs and traces | nothing: parameters are never logged, and the messages of `FieldProtectionException` name the purpose and the key id |
| Job runs, integration events, emails | nothing, because they carry identifiers only; never put a protected number into an email's text |

## The key

`Erp:Platform:FieldProtection:EncryptionKey` is `<key id>:<32 random bytes in base64>`, one per environment, read through a Key Vault reference; `RetiredEncryptionKeys` lists former keys, which only open values. `KeyRing` takes a changed value up without a restart. The API protects and opens a probe when it starts (`FieldProtectionStartupCheck`) and logs `Field protection ready with encryption key {KeyId}`; without a usable key it does not start. The migrator and `dotnet ef` build the same models and need none, as long as no code migration or seeder saves or opens a protected value; a migrator program that has one names the setting ([ADR-0074](../adr/0074-changes-of-the-database-that-need-the-program-code-migrations-kept-in-the-migrations-history.md)). `TestDatabaseHost` migrates with the key of the test process (`TestFieldProtection`). Creating and rotating the key is the [secrets runbook](../operations/runbooks/secrets.md), section 5f; a value stays under the key that wrote it until the value itself changes, because saving a record writes only what changed, so a retired key is removed only when no row names its id, neither in the database nor in a copy of it that can still be restored (12 months for a monthly copy).

## Types

| Folder | Types |
|---|---|
| `BuildingBlocks.Encryption/Keys` | `EncryptionKey`, `EncryptionKeys` (parsing), `EncryptionKeySet`, `KeyRing<TOptions>`, `EncryptionKeySource`, `IEncryptionKeySettings`; internal, shared with `BuildingBlocks.Attachments` |
| `BuildingBlocks.Encryption/Fields` | `IFieldProtector`, `FieldProtectorTextExtensions`, `FieldProtectionFormat`, `FieldProtectionException`, `FieldProtectionOptions` public; `FieldProtector`, `FieldProtectionStartupCheck` internal |
| `BuildingBlocks.Persistence/Protection` | `ProtectedPropertyConventions` (`IsProtected`, `PurposeOf`) and `ProtectedPropertyQueryGuard` public; the convention that sets the converter (`FieldProtectionConvention`), the converter, the query visitor and the model cache key internal |

Tests take a protector from `TestFieldProtection` of `Dewiride.Erp.Testing`, whose key is made anew for each test process.
