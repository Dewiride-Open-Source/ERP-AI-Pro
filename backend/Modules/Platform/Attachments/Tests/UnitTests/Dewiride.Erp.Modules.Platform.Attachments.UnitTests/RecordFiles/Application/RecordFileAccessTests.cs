using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application;

public sealed class RecordFileAccessTests
{
    [Fact]
    public async Task RequireAsync_KnownRecord_AsksItsModuleWithTheCallersPermissions()
    {
        var keeper = new FixedKeeper(RecordFileRights.Change);
        var record = Access.Paper with { CallerHolds = permission => permission == "held" };

        var allowed = await Access.With([keeper]).RequireAsync(record, RecordFileRights.Read, TestContext.Current.CancellationToken);

        Assert.Equal(Access.OwnerOfPaper, allowed.Value);
        Assert.Equal(record.Id, keeper.AskedFor);
        Assert.True(keeper.CallerHolds!("held"));
        Assert.False(keeper.CallerHolds!("not-held"));
    }

    [Theory]
    [InlineData(nameof(RecordFileRights.Read), nameof(RecordFileRights.Read))]
    [InlineData(nameof(RecordFileRights.Change), nameof(RecordFileRights.Read))]
    [InlineData(nameof(RecordFileRights.Change), nameof(RecordFileRights.Change))]
    public async Task RequireAsync_EnoughRights_AnswersTheRecordThatOwnsTheFiles(string held, string needed)
    {
        var allowed = await Access.With(Enum.Parse<RecordFileRights>(held)).RequireAsync(Access.Paper, Enum.Parse<RecordFileRights>(needed), TestContext.Current.CancellationToken);

        Assert.Equal(Access.OwnerOfPaper, allowed.Value);
    }

    [Fact]
    public async Task RequireAsync_ReaderWhoWantsToChange_IsForbidden()
    {
        var refused = await Access.With(RecordFileRights.Read).RequireAsync(Access.Paper, RecordFileRights.Change, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordChangeForbidden, refused.Error);
    }

    [Fact]
    public async Task RequireAsync_NoRightsOnTheRecord_AnswersThatThereIsNoSuchRecord()
    {
        var refused = await Access.With(RecordFileRights.None).RequireAsync(Access.Paper, RecordFileRights.Read, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, refused.Error);
    }

    [Theory]
    [InlineData("platform.attachments.letters")]
    [InlineData("Platform.Attachments.Papers")]
    [InlineData("papers")]
    public async Task RequireAsync_TypeWhoseFilesNoModuleKeeps_AnswersThatThereIsNoSuchRecord(string type)
    {
        var refused = await Access.With(RecordFileRights.Change).RequireAsync(Access.Paper with { Type = type }, RecordFileRights.Read, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, refused.Error);
    }

    [Fact]
    public async Task RequireAsync_ModuleOfTheRecordSwitchedOff_AnswersThatThereIsNoSuchRecordWithoutAskingIt()
    {
        var keeper = new FixedKeeper(RecordFileRights.Change);

        var refused = await Access.With([keeper], moduleIsOn: false).RequireAsync(Access.Paper, RecordFileRights.Read, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, refused.Error);
        Assert.Null(keeper.AskedFor);
    }

    [Fact]
    public async Task RequireAsync_RecordOfAModuleThisHostDoesNotRun_AnswersThatThereIsNoSuchRecord()
    {
        var keeper = new FixedKeeper(RecordFileRights.Change, "finance.sales.invoices");

        var refused = await Access.With([keeper]).RequireAsync(new RequestedRecord("finance.sales.invoices", Guid.CreateVersion7(), _ => true), RecordFileRights.Read, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, refused.Error);
        Assert.Null(keeper.AskedFor);
    }
}
