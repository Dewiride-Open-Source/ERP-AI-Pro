using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class SourceLayoutTests(CommunityScope scope) : SourceLayoutRules(scope), IClassFixture<CommunityScope>;
