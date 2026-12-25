# Field protection

PAN, Aadhaar and bank account numbers are encrypted by the ERP before they are saved, so nobody who opens the database can read one ([ADR-0072](../adr/0072-field-protection-identity-numbers-encrypted-by-the-erp-under-a-purpose-per-column.md)). No product record holds such a number yet; the example the tests use is `SamplePayee` of the building blocks' integration tests.

## Protecting a property

1. Give the property a maximum length and a purpose in its entity configuration:

   ```csharp
   builder.Property(p => p.Pan).HasMaxLength(10).IsProtected("hr.core.employees.pan");
   ```

2. Take the protector in the context's constructor and pass it on:

   ```csharp
   internal sealed class HrDbContext(DbContextOptions<HrDbContext> options, IFieldProtector protector) : ModuleDbContext(options, SchemaName, protector)
   ```

3. Add the migration. The column is `varbinary` of three bytes a character and 62 more, `varbinary(92)` for a PAN.

The purpose is `<domain>.<module>.<feature>.<property>`, lower-case kebab segments under the module's permission prefix, and names one column only. It is part of what authenticates every stored value, so it stays when a class or column is renamed; changing it needs a migration that opens and protects every value again.

The property is an ordinary `string?` of an entity in the domain and in handlers; a member of a complex type has no `IsProtected` yet. Validate the number before it is saved, and mask it in every answer that does not have to show it whole.

## What is refused

| Where | What | When |
|---|---|---|
| Entity configuration | a property that is not a string, has no maximum length, is part of a key, a foreign key or an index, or is a concurrency token; a purpose that is not four kebab segments; a context that passes no protector; a query filter that compares the property | the model is built |
| Queries | the property in a filter, an order, a group, a join key, `Distinct`, an aggregate or a computed value | the query is compiled, with a message naming the property (`ProtectedPropertyQueryGuard`) |
| Architecture tests | a property named after a PAN, an Aadhaar or an account number that is stored as text; a purpose used twice or outside its module's prefix (`FieldProtectionRules`) | the build |

A query may read the property whole in its last projection, page and count what it read, and ask whether it is null. Anything else is done in memory with the values read.

## Where else a value could be read

| Place | What it holds |
|---|---|
| Change records, the audit trail page and its export | the kind `withheld` and the word `withheld`, or null where the property was empty: that a number was set, changed or removed, never which |
| Stored replies of create requests (`platform_idempotency.IdempotencyKeys`) | the body and the request's fingerprint, both protected under purposes of their own |
| Logs and traces | nothing: parameters are never logged, and the messages of `FieldProtectionException` name the purpose and the key id |
| Job runs, integration events, emails | nothing, because they carry identifiers only; never put a protected number into an email's text |

## The key

`Erp:Platform:FieldProtection:EncryptionKey` is `<key id>:<32 random bytes in base64>`, one per environment, read through a Key Vault reference; `RetiredEncryptionKeys` lists former keys, which only open values. `KeyRing` takes a changed value up without a restart. The API protects and opens a probe when it starts (`FieldProtectionStartupCheck`) and logs `Field protection ready with encryption key {KeyId}`; without a usable key it does not start. The migrator, `dotnet ef` and the test database host build the same models and need none. Creating and rotating the key is the [secrets runbook](../operations/runbooks/secrets.md), section 5f; a value stays under the key that wrote it until it is saved again, so a retired key is removed only when no row names its id.

## Types

| Folder | Types |
|---|---|
| `BuildingBlocks.Encryption/Keys` | `EncryptionKey`, `EncryptionKeys` (parsing), `EncryptionKeySet`, `KeyRing<TOptions>`, `EncryptionKeySource`, `IEncryptionKeySettings`; internal, shared with `BuildingBlocks.Attachments` |
| `BuildingBlocks.Encryption/Fields` | `IFieldProtector`, `FieldProtectorTextExtensions`, `FieldProtectionFormat`, `FieldProtectionException`, `FieldProtectionOptions` public; `FieldProtector`, `FieldProtectionStartupCheck` internal |
| `BuildingBlocks.Persistence/Protection` | `ProtectedPropertyConventions` (`IsProtected`, `PurposeOf`) and `ProtectedPropertyQueryGuard` public; the converter, the query visitor and the model cache key internal |

Tests take a protector from `TestFieldProtection` of `Dewiride.Erp.Testing`, whose key is made anew for each test process.
