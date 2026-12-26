using System.Net;
using Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;
using Dewiride.Erp.Modules.Identity.Users.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.PublicApi;

public sealed class DesignationDirectoryTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task EntriesOfAsync_KeptAndDeletedDesignations_NamesBothAndLeavesOutAnUnknownId()
    {
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);
        var kept = await OrganisationApi.CreateDesignationAsync(client, OrganisationApi.UniqueName("Architect"));
        var deleted = await OrganisationApi.CreateDesignationAsync(client, OrganisationApi.UniqueName("Trainee"));
        using var deletion = await client.DeleteAsync(OrganisationApi.Designations($"/{deleted.Id}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);

        var entries = await EntriesOfAsync(kept.Id, deleted.Id, kept.Id, Guid.CreateVersion7());

        Assert.Equal(
            [new DesignationEntry(kept.Id, kept.Name, IsDeleted: false), new DesignationEntry(deleted.Id, deleted.Name, IsDeleted: true)],
            entries.OrderBy(entry => entry.IsDeleted));
    }

    [Fact]
    public async Task EntriesOfAsync_NoneAskedFor_IsEmpty()
    {
        Assert.Empty(await EntriesOfAsync());
    }

    private async Task<IReadOnlyList<DesignationEntry>> EntriesOfAsync(params Guid[] designationIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IDesignations>().EntriesOfAsync(designationIds, TestContext.Current.CancellationToken);
    }
}
