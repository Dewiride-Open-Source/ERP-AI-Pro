using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Auditing.Changes;

public sealed class RecordedEntityTypesTests
{
    [Theory]
    [InlineData("identity.users.people", true)]
    [InlineData("platform.attachments.files", true)]
    [InlineData("finance.sales-ai.invoice-lines", true)]
    [InlineData("a1.b2.c3", true)]
    [InlineData("identity.users", false)]
    [InlineData("identity.users.people.roles", false)]
    [InlineData("Identity.users.people", false)]
    [InlineData("identity_users.Users", false)]
    [InlineData("identity..people", false)]
    [InlineData("-identity.users.people", false)]
    [InlineData("identity.users-.people", false)]
    [InlineData("identity.users.1people", false)]
    [InlineData("identity.users.people\n", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsWellFormedKey_Key_IsThreeLowerCaseKebabSegments(string? key, bool wellFormed)
    {
        Assert.Equal(wellFormed, ChangeRecordConventions.IsWellFormedKey(key));
    }

    [Fact]
    public void IsWellFormedKey_KeyLongerThanItsColumn_IsRefused()
    {
        var longest = $"{new string('a', 21)}.{new string('b', 21)}.{new string('c', 20)}";

        Assert.Equal(ChangeRecordMapping.KeyMaxLength, longest.Length);
        Assert.True(ChangeRecordConventions.IsWellFormedKey(longest));
        Assert.False(ChangeRecordConventions.IsWellFormedKey(longest + "c"));
    }

    [Fact]
    public void RecordChangesAs_MalformedKey_FailsTheModel()
    {
        var failure = Assert.Throws<ArgumentException>(() => new MalformedKeyContext());

        Assert.Contains("identity_users.Users", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReferencesRecordsOf_MalformedKey_FailsTheModel()
    {
        var failure = Assert.Throws<ArgumentException>(() => new MalformedReferenceContext());

        Assert.Contains("identity_users.Users", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReferencedKeyOf_Property_IsTheKeyItDeclaresOrThatOfItsForeignKeyAndOtherwiseNothing()
    {
        using var context = new CaptureContext();
        var paper = context.Model.FindEntityType(typeof(CaptureContext.Paper))!;
        var widget = context.Model.FindEntityType(typeof(CaptureContext.Widget))!;

        Assert.Equal(CaptureContext.OwnerKey, RecordedEntityTypes.ReferencedKeyOf(paper.FindProperty(nameof(CaptureContext.Paper.OwnerId))!));
        Assert.Equal(CaptureContext.CategoryKey, RecordedEntityTypes.ReferencedKeyOf(widget.FindProperty(nameof(CaptureContext.Widget.CategoryId))!));
        Assert.Null(RecordedEntityTypes.ReferencedKeyOf(widget.FindProperty(nameof(CaptureContext.Widget.ExternalId))!));
    }

    [Fact]
    public void IsRecorded_EntityType_IsTrueOnlyForAuditableTypesThatAreNotOwned()
    {
        using var context = new CaptureContext();
        using var rules = new RulesContext();

        Assert.True(RecordedEntityTypes.IsRecorded(context.Model.FindEntityType(typeof(CaptureContext.Widget))!));
        Assert.False(RecordedEntityTypes.IsRecorded(context.Model.FindEntityType(typeof(CaptureContext.LogEntry))!));
        Assert.False(RecordedEntityTypes.IsRecorded(context.Model.FindEntityType(typeof(CaptureContext.Plain))!));
        Assert.False(RecordedEntityTypes.IsRecorded(context.Model.FindEntityType(typeof(ChangeRecord))!));
        Assert.False(RecordedEntityTypes.IsRecorded(OwnedNoteType(rules)));
    }

    [Fact]
    public void ProblemsOf_RecordedTypesOfAWellFormedModel_AreNone()
    {
        using var context = new CaptureContext();

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            Assert.Empty(RecordedEntityTypes.ProblemsOf(entityType));
        }
    }

    [Fact]
    public void ProblemsOf_TypeWithoutAChangeKey_AsksForOne()
    {
        Assert.Contains(ProblemsOf<Unkeyed>(), problem => problem.Contains("RecordChangesAs", StringComparison.Ordinal));
    }

    [Fact]
    public void ProblemsOf_KeyOfAProviderTypeOtherThanGuid_AsksForAGuidKey()
    {
        Assert.Contains("single key of a Guid provider type that is set in code", Assert.Single(ProblemsOf<Numbered>()), StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_GuidKeyTheModelOrTheStoreGenerates_AsksForOneSetInCode()
    {
        Assert.Contains("single key of a Guid provider type that is set in code", Assert.Single(ProblemsOf<Generated>()), StringComparison.Ordinal);
        Assert.Contains("single key of a Guid provider type that is set in code", Assert.Single(ProblemsOf<Defaulted>()), StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_OwnedAuditableType_SaysItsChangesWouldGoUnrecorded()
    {
        using var context = new RulesContext();

        var problem = Assert.Single(RecordedEntityTypes.ProblemsOf(OwnedNoteType(context)));

        Assert.Contains("is owned", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_OwnedNavigation_SaysTheCaptureCannotRecordIt()
    {
        Assert.Contains(ProblemsOf<Holder>(), problem => problem.Contains("owned navigation", StringComparison.Ordinal));
    }

    [Fact]
    public void ProblemsOf_CollectionOfComplexValues_SaysTheCaptureCannotRecordIt()
    {
        Assert.Contains($"{nameof(Lined)}.{nameof(Lined.Lines)} is a collection of complex values", Assert.Single(ProblemsOf<Lined>()), StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_CascadeFromAPrincipal_AsksToRestrictIt()
    {
        Assert.Contains(ProblemsOf<Child>(), problem => problem.Contains("Cascade delete", StringComparison.Ordinal));
        Assert.Empty(ProblemsOf<Parent>());
    }

    [Fact]
    public void ProblemsOf_ForeignKeyAPrincipalsDeletionSetsToNull_AsksToRestrictIt()
    {
        Assert.Contains("is changed by a SetNull delete of", Assert.Single(ProblemsOf<Nulled>()), StringComparison.Ordinal);
        Assert.Contains("is changed by a ClientSetNull delete of", Assert.Single(ProblemsOf<ClientNulled>()), StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_SubjectThatIsNotARequiredForeignKey_SaysWhatItMustBe()
    {
        Assert.Contains(ProblemsOf<Filed>(), problem => problem.Contains("required single-property foreign key to a recorded type", StringComparison.Ordinal));
    }

    [Fact]
    public void ProblemsOf_SubjectNamedByTwoPropertiesThatCannotHoldARecord_SaysWhatTheyMustBe()
    {
        Assert.Contains("must be a change key of at most 64 characters and a Guid, both optional", Assert.Single(ProblemsOf<Unbounded>()), StringComparison.Ordinal);
        Assert.Contains("must be a change key of at most 64 characters and a Guid, both optional", Assert.Single(ProblemsOf<Bound>()), StringComparison.Ordinal);
    }

    [Fact]
    public void ProblemsOf_ReferenceDeclaredForATextOrAForeignKey_SaysWhatMayDeclareOne()
    {
        var problems = ProblemsOf<Pointing>();

        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, problem => problem.Contains($"{nameof(Pointing)}.{nameof(Pointing.Name)} references test.elsewhere.people", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains($"{nameof(Pointing)}.{nameof(Pointing.ParentId)} references test.elsewhere.people", StringComparison.Ordinal));
    }

    [Fact]
    public void KeyOf_DerivedType_IsTheKeyOfItsRoot()
    {
        using var context = new RulesContext();

        Assert.Equal("test.rules.bases", RecordedEntityTypes.KeyOf(context.Model.FindEntityType(typeof(Derived))!));
    }

    [Fact]
    public void SubjectKeyOf_TypeFiledUnderAnother_IsItsForeignKeyAndOtherwiseNothing()
    {
        using var context = new CaptureContext();

        var subject = RecordedEntityTypes.SubjectKeyOf(context.Model.FindEntityType(typeof(CaptureContext.Part))!);

        Assert.NotNull(subject);
        Assert.Equal(nameof(CaptureContext.Part.WidgetId), Assert.Single(subject.Properties).Name);
        Assert.Same(context.Model.FindEntityType(typeof(CaptureContext.Widget)), subject.PrincipalEntityType);
        Assert.Null(RecordedEntityTypes.SubjectKeyOf(context.Model.FindEntityType(typeof(CaptureContext.Widget))!));
    }

    private static IReadOnlyList<string> ProblemsOf<TEntity>()
    {
        using var context = new RulesContext();

        return RecordedEntityTypes.ProblemsOf(context.Model.FindEntityType(typeof(TEntity))!);
    }

    private static IEntityType OwnedNoteType(RulesContext context) =>
        context.Model.FindEntityType(typeof(Owner))!.FindNavigation(nameof(Owner.Note))!.TargetEntityType;

    private sealed class RulesContext() : ModuleDbContext(new DbContextOptionsBuilder<RulesContext>().UseSqlServer().Options, "test_rules")
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Unkeyed>().Property(u => u.Id).ValueGeneratedNever();
            modelBuilder.Entity<Numbered>().RecordChangesAs("test.rules.numbered").Property(n => n.Id).ValueGeneratedNever();
            modelBuilder.Entity<Generated>().RecordChangesAs("test.rules.generated");
            modelBuilder.Entity<Defaulted>(defaulted =>
            {
                defaulted.RecordChangesAs("test.rules.defaulted");
                defaulted.Property(d => d.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
            });
            modelBuilder.Entity<Lined>(lined =>
            {
                lined.RecordChangesAs("test.rules.lined");
                lined.Property(l => l.Id).ValueGeneratedNever();
                lined.ComplexCollection(l => l.Lines, lines => lines.ToJson());
            });
            modelBuilder.Entity<Owner>(owner =>
            {
                owner.Property(o => o.Id).ValueGeneratedNever();
                owner.OwnsOne(o => o.Note);
            });
            modelBuilder.Entity<Holder>(holder =>
            {
                holder.RecordChangesAs("test.rules.holders");
                holder.Property(h => h.Id).ValueGeneratedNever();
                holder.OwnsOne(h => h.Detail);
            });
            modelBuilder.Entity<Parent>(parent =>
            {
                parent.RecordChangesAs("test.rules.parents");
                parent.Property(p => p.Id).ValueGeneratedNever();
            });
            modelBuilder.Entity<Child>(child =>
            {
                child.RecordChangesAs("test.rules.children");
                child.Property(c => c.Id).ValueGeneratedNever();
                child.HasOne<Parent>().WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<Nulled>(nulled =>
            {
                nulled.RecordChangesAs("test.rules.nulled");
                nulled.Property(n => n.Id).ValueGeneratedNever();
                nulled.HasOne<Parent>().WithMany().HasForeignKey(n => n.ParentId).OnDelete(DeleteBehavior.SetNull);
            });
            modelBuilder.Entity<ClientNulled>(nulled =>
            {
                nulled.RecordChangesAs("test.rules.client-nulled");
                nulled.Property(n => n.Id).ValueGeneratedNever();
                nulled.HasOne<Parent>().WithMany().HasForeignKey(n => n.ParentId).OnDelete(DeleteBehavior.ClientSetNull);
            });
            modelBuilder.Entity<Filed>(filed =>
            {
                filed.RecordChangesAs("test.rules.filed");
                filed.FileChangesUnder(f => f.ParentId);
                filed.Property(f => f.Id).ValueGeneratedNever();
                filed.HasOne<Parent>().WithMany().HasForeignKey(f => f.ParentId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Unbounded>(unbounded =>
            {
                unbounded.RecordChangesAs("test.rules.unbounded");
                unbounded.FileChangesUnder(u => u.RecordType, u => u.RecordId);
                unbounded.Property(u => u.Id).ValueGeneratedNever();
            });
            modelBuilder.Entity<Bound>(bound =>
            {
                bound.RecordChangesAs("test.rules.bound");
                bound.FileChangesUnder(b => b.RecordType, b => b.RecordId);
                bound.Property(b => b.RecordType).HasMaxLength(64).IsRequired();
                bound.Property(b => b.Id).ValueGeneratedNever();
            });
            modelBuilder.Entity<Pointing>(pointing =>
            {
                pointing.RecordChangesAs("test.rules.pointing");
                pointing.Property(p => p.Id).ValueGeneratedNever();
                pointing.Property(p => p.Name).ReferencesRecordsOf("test.elsewhere.people");
                pointing.Property(p => p.ParentId).ReferencesRecordsOf("test.elsewhere.people");
                pointing.HasOne<Parent>().WithMany().HasForeignKey(p => p.ParentId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Base>(root =>
            {
                root.RecordChangesAs("test.rules.bases");
                root.Property(b => b.Id).ValueGeneratedNever();
            });
            modelBuilder.Entity<Derived>();
            base.OnModelCreating(modelBuilder);
        }
    }

    private sealed class MalformedKeyContext() : ModuleDbContext(new DbContextOptionsBuilder<MalformedKeyContext>().UseSqlServer().Options, "test_malformed")
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Unkeyed>().RecordChangesAs("identity_users.Users");
            base.OnModelCreating(modelBuilder);
        }
    }

    private sealed class MalformedReferenceContext() : ModuleDbContext(new DbContextOptionsBuilder<MalformedReferenceContext>().UseSqlServer().Options, "test_malformed_reference")
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Filed>().Property(f => f.ParentId).ReferencesRecordsOf("identity_users.Users");
            base.OnModelCreating(modelBuilder);
        }
    }

    private abstract class Audited : IAuditable
    {
        public DateTimeOffset CreatedAt { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTimeOffset? ModifiedAt { get; set; }

        public Guid? ModifiedBy { get; set; }
    }

    private sealed class Unkeyed : Audited
    {
        public Guid Id { get; set; }
    }

    private sealed class Numbered : Audited
    {
        public int Id { get; set; }
    }

    private sealed class Generated : Audited
    {
        public Guid Id { get; set; }
    }

    private sealed class Defaulted : Audited
    {
        public Guid Id { get; set; }
    }

    private sealed class Lined : Audited
    {
        public Guid Id { get; set; }

        public List<LineItem> Lines { get; set; } = [];
    }

    private sealed class LineItem
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class Owner
    {
        public Guid Id { get; set; }

        public OwnedNote Note { get; set; } = new();
    }

    private sealed class OwnedNote : Audited
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class Holder : Audited
    {
        public Guid Id { get; set; }

        public HolderDetail Detail { get; set; } = new();
    }

    private sealed class HolderDetail
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class Parent : Audited
    {
        public Guid Id { get; set; }
    }

    private sealed class Child : Audited
    {
        public Guid Id { get; set; }

        public Guid ParentId { get; set; }
    }

    private sealed class Nulled : Audited
    {
        public Guid Id { get; set; }

        public Guid? ParentId { get; set; }
    }

    private sealed class ClientNulled : Audited
    {
        public Guid Id { get; set; }

        public Guid? ParentId { get; set; }
    }

    private sealed class Filed : Audited
    {
        public Guid Id { get; set; }

        public Guid? ParentId { get; set; }
    }

    private sealed class Unbounded : Audited
    {
        public Guid Id { get; set; }

        public string? RecordType { get; set; }

        public Guid? RecordId { get; set; }
    }

    private sealed class Bound : Audited
    {
        public Guid Id { get; set; }

        public string? RecordType { get; set; }

        public Guid? RecordId { get; set; }
    }

    private sealed class Pointing : Audited
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public Guid ParentId { get; set; }
    }

    private class Base : Audited
    {
        public Guid Id { get; set; }
    }

    private sealed class Derived : Base
    {
        public string Extra { get; set; } = string.Empty;
    }
}
