using Dewiride.Erp.BuildingBlocks.Attachments.Records;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Attachments.Records;

public sealed class OwningRecordTests
{
    [Fact]
    public void Constructor_ChangeKeyAndId_KeepsBoth()
    {
        var id = Guid.CreateVersion7();

        var record = new OwningRecord("clients.core.engagements", id);

        Assert.Equal(("clients.core.engagements", id), (record.Type, record.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("clients.core")]
    [InlineData("Clients.Core.Engagements")]
    [InlineData("clients.core.engagements.files")]
    public void Constructor_TypeThatIsNoChangeKey_Throws(string malformed)
    {
        Assert.Throws<ArgumentException>("type", () => new OwningRecord(malformed, Guid.CreateVersion7()));
    }

    [Fact]
    public void Constructor_EmptyId_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>("id", () => new OwningRecord("clients.core.engagements", Guid.Empty));
    }
}
