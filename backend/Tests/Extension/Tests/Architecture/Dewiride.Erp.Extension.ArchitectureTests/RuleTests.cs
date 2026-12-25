using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.ArchitectureRules.Rules.Persistence;

namespace Dewiride.Erp.Extension.ArchitectureTests;

public sealed class AggregateTests(ExtensionScope scope) : AggregateRules(scope), IClassFixture<ExtensionScope>;

public sealed class ApprovalTests(ExtensionScope scope) : ApprovalRules(scope), IClassFixture<ExtensionScope>;

public sealed class ChangeRecordTests(ExtensionScope scope) : ChangeRecordRules(scope), IClassFixture<ExtensionScope>;

public sealed class FieldProtectionTests(ExtensionScope scope) : FieldProtectionRules(scope), IClassFixture<ExtensionScope>;

public sealed class IntegrationEventTests(ExtensionScope scope) : IntegrationEventRules(scope), IClassFixture<ExtensionScope>;

public sealed class JobTests(ExtensionScope scope) : JobRules(scope), IClassFixture<ExtensionScope>;

public sealed class LayerTests(ExtensionScope scope) : LayerRules(scope), IClassFixture<ExtensionScope>;

public sealed class LentTableTests(ExtensionScope scope) : LentTableRules(scope), IClassFixture<ExtensionScope>;

public sealed class ModuleBoundaryTests(ExtensionScope scope) : ModuleBoundaryRules(scope), IClassFixture<ExtensionScope>;

public sealed class ModuleCatalogTests(ExtensionScope scope) : ModuleCatalogRules(scope), IClassFixture<ExtensionScope>;

public sealed class PersistenceTests(ExtensionScope scope) : PersistenceRules(scope), IClassFixture<ExtensionScope>;

public sealed class RequestRecordTests(ExtensionScope scope) : RequestRecordRules(scope), IClassFixture<ExtensionScope>;

public sealed class SourceLayoutTests(ExtensionScope scope) : SourceLayoutRules(scope), IClassFixture<ExtensionScope>;
