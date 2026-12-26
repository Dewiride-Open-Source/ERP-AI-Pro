using Dewiride.Erp.ArchitectureRules.Rules.Persistence;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.ArchitectureTests.Rules.Persistence;

public sealed class ChangeRecordTests(CommunityScope scope) : ChangeRecordRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void ModuleContexts_OfTheCommunity_RecordTypesOfTheirOwn() => Assert.NotEmpty(Scope.Modules.SelectMany(module => RecordedTypesOf(module.GetType().Assembly)));

    [Fact]
    public void RecordFiles_OfTheCommunity_AreKeptByAModule()
    {
        using var scope = Scope.Services.CreateScope();

        Assert.NotEmpty(KeepersIn(scope));
    }

    [Fact]
    public void UnrecordedEntityTypes_ProbeContexts_AcceptTheSharedTablesAndRefuseAnyOtherType()
    {
        using var recording = new ProbeContexts.Recording();
        using var borrowing = new ProbeContexts.Borrowing();
        using var foreign = new ProbeContexts.Foreign();

        Assert.Empty(UnrecordedEntityTypes(recording.Model, typeof(ProbeContexts.Recording)));
        Assert.Empty(UnrecordedEntityTypes(borrowing.Model, typeof(ProbeContexts.Borrowing)));
        Assert.Contains(ProbeContexts.Foreign.BagName, Assert.Single(UnrecordedEntityTypes(foreign.Model, typeof(ProbeContexts.Foreign))), StringComparison.Ordinal);
    }

    [Fact]
    public void SharedKeys_TwoRecordedTypesSharingAKey_AreReportedAndATypeDerivedFromARecordedTypeIsNot()
    {
        using var probe = new ProbeContext();

        var shared = Assert.Single(SharedKeys(RecordedTypesOf(probe)));

        Assert.StartsWith($"{ProbeContext.SharedKey} names ", shared, StringComparison.Ordinal);
        Assert.Contains(nameof(ProbeLedger), shared, StringComparison.Ordinal);
        Assert.Contains(nameof(ProbeJournal), shared, StringComparison.Ordinal);
    }

    [Fact]
    public void KeysOutside_KeyOutsideTheModulesPermissionPrefix_IsReported()
    {
        using var probe = new ProbeContext();

        var outside = Assert.Single(KeysOutside(RecordedTypesOf(probe), ProbeContext.PermissionPrefix));

        Assert.Equal($"{nameof(ProbeStray)} records its changes as {ProbeContext.StrayKey}, outside {ProbeContext.PermissionPrefix}", outside);
    }

    [Fact]
    public void KeysOutside_AModuleContextMappingTheNumbering_LeavesTheNumberingsKeysToItsBuildingBlock()
    {
        using var probe = new ProbeContexts.Borrowing();
        var recorded = RecordedTypesOf(probe).ToList();

        Assert.Contains(recorded, entityType => entityType.ClrType == typeof(NumberSeries));
        Assert.Contains(recorded, entityType => entityType.ClrType == typeof(NumberSeriesYear));
        Assert.Empty(KeysOutside(OwnedBy(recorded, typeof(ProbeContexts.Borrowing).Assembly), ProbeContext.PermissionPrefix));
        Assert.Empty(recorded.SelectMany(RecordedEntityTypes.ProblemsOf));
    }

    [Fact]
    public void KeysOutside_AModuleContextMappingTheApprovals_LeavesTheApprovalsKeysToItsBuildingBlock()
    {
        using var probe = new ProbeContexts.Approving();
        var recorded = RecordedTypesOf(probe).ToList();

        Assert.Contains(recorded, entityType => entityType.ClrType == typeof(ApprovalRequest));
        Assert.Contains(recorded, entityType => entityType.ClrType == typeof(ApprovalStep));
        Assert.Single(OwnedBy(recorded, typeof(ProbeContexts.Approving).Assembly));
        Assert.Empty(KeysOutside(OwnedBy(recorded, typeof(ProbeContexts.Approving).Assembly), ProbeContext.PermissionPrefix));
        Assert.Empty(recorded.SelectMany(RecordedEntityTypes.ProblemsOf));
    }

    [Fact]
    public void NamingProblems_KeyNoTypeRecordsAndKeyNamedTwice_AreReported()
    {
        var problems = NamingProblems(
            new HashSet<string>([ProbeContext.SharedKey], StringComparer.Ordinal),
            [new ProbeNames(ProbeContext.SharedKey, ProbeContext.StrayKey), new ProbeNames(ProbeContext.SharedKey)]);

        Assert.Equal(
            [
                $"{nameof(ProbeNames)} names {ProbeContext.StrayKey}, which no recorded type declares",
                $"{ProbeContext.SharedKey} is named by {nameof(ProbeNames)} and {nameof(ProbeNames)}",
            ],
            problems);
    }

    [Fact]
    public void UnknownReferences_PropertyThatReferencesAKeyNoTypeRecords_IsReported()
    {
        using var probe = new ProbeContext();
        var recorded = RecordedTypesOf(probe).ToList();

        Assert.Empty(UnknownReferences(new HashSet<string>([ProbeContext.SharedKey], StringComparer.Ordinal), recorded));
        Assert.Equal(
            $"{nameof(ProbeStray)}.{nameof(ProbeStray.LedgerId)} references {ProbeContext.SharedKey}, which no recorded type declares",
            Assert.Single(UnknownReferences(new HashSet<string>([ProbeContext.StrayKey], StringComparer.Ordinal), recorded)));
    }

    [Fact]
    public void KeepingProblems_UnknownKeyAnotherModulesKeyAndKeyKeptTwice_AreReported()
    {
        var recorded = new HashSet<string>([ProbeContext.SharedKey, ProbeContext.StrayKey], StringComparer.Ordinal);

        Assert.Empty(KeepingProblems(recorded, [(new ProbeKeeper(ProbeContext.SharedKey), ProbeContext.PermissionPrefix)]));
        Assert.Equal(
            [
                $"{nameof(ProbeKeeper)} keeps the files of probe.ledgers.unknown, which no recorded type declares",
                $"{nameof(ProbeKeeper)} keeps the files of {ProbeContext.StrayKey}, outside {ProbeContext.PermissionPrefix}",
                $"{nameof(ProbeKeeper)} keeps the files of {ProbeContext.StrayKey}, outside every module",
                $"The files of {ProbeContext.StrayKey} are kept by {nameof(ProbeKeeper)} and {nameof(ProbeKeeper)}",
            ],
            KeepingProblems(
                recorded,
                [
                    (new ProbeKeeper("probe.ledgers.unknown"), ProbeContext.PermissionPrefix),
                    (new ProbeKeeper(ProbeContext.StrayKey), ProbeContext.PermissionPrefix),
                    (new ProbeKeeper(ProbeContext.StrayKey), null),
                ]));
    }

    private sealed class ProbeContext() : ModuleDbContext(new DbContextOptionsBuilder<ProbeContext>().UseSqlServer().Options, "probe_ledgers")
    {
        public const string PermissionPrefix = "probe.ledgers.";

        public const string SharedKey = "probe.ledgers.entries";

        public const string StrayKey = "probe.other.strays";

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProbeLedger>().RecordChangesAs(SharedKey).Property(l => l.Id).ValueGeneratedNever();
            modelBuilder.Entity<ProbeJournal>().RecordChangesAs(SharedKey).Property(j => j.Id).ValueGeneratedNever();
            modelBuilder.Entity<ProbeAccount>().RecordChangesAs("probe.ledgers.accounts").Property(a => a.Id).ValueGeneratedNever();
            modelBuilder.Entity<ProbeSavingsAccount>();
            modelBuilder.Entity<ProbeStray>().RecordChangesAs(StrayKey).Property(s => s.Id).ValueGeneratedNever();
            modelBuilder.Entity<ProbeStray>().Property(s => s.LedgerId).ReferencesRecordsOf(SharedKey);
            base.OnModelCreating(modelBuilder);
        }
    }

    private abstract class ProbeAudited : IAuditable
    {
        public Guid Id { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTimeOffset? ModifiedAt { get; set; }

        public Guid? ModifiedBy { get; set; }
    }

    private sealed class ProbeLedger : ProbeAudited;

    private sealed class ProbeJournal : ProbeAudited;

    private class ProbeAccount : ProbeAudited;

    private sealed class ProbeSavingsAccount : ProbeAccount;

    private sealed class ProbeStray : ProbeAudited
    {
        public Guid LedgerId { get; set; }
    }

    private sealed class ProbeKeeper(string recordType) : IRecordFiles
    {
        public string RecordType { get; } = recordType;

        public Task<RecordFileRights> RightsAsync(Guid recordId, Func<string, bool> holdsPermission, CancellationToken cancellationToken) => Task.FromResult(RecordFileRights.None);
    }

    private sealed class ProbeNames(params string[] entityTypes) : IRecordNames
    {
        public IReadOnlySet<string> EntityTypes { get; } = entityTypes.ToHashSet(StringComparer.Ordinal);

        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
    }
}
