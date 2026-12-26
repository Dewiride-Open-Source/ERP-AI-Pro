using System.Net;
using System.Text.Json;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.EndToEnd;
using Dewiride.Erp.Testing.EndToEnd.Finance;

namespace Dewiride.Erp.Host.Api.IntegrationTests.EndToEnd;

public sealed class CompanyGstRoutesTests(CompanyGstRoutesTests.Fixture fixture) : IClassFixture<CompanyGstRoutesTests.Fixture>
{
    private const string Registration = "/api/finance/core/gst-registration";

    [Fact]
    public async Task Post_Resets_RemovesTheCompanysNumberWithItsLetters()
    {
        using var administrator = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var anonymous = fixture.Factory.CreateClient();
        using var before = await ResetAsync(anonymous);
        using var number = await EnterAsync(administrator, Registration, new { gstin = "27AAAAA0000A1Z5" });
        using var letter = await EnterAsync(administrator, $"{Registration}/letters-of-undertaking", new { financialYear = "2026-27", number = "AD270326000000A" });

        using var reset = await ResetAsync(anonymous);

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.NoContent],
            new[] { before, number, letter, reset }.Select(response => response.StatusCode));
        var left = await administrator.GetFromJsonAsync<JsonElement>(new Uri(Registration, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal((JsonValueKind.Null, 0), (left.GetProperty("gstin").ValueKind, left.GetProperty("lettersOfUndertaking").GetArrayLength()));
    }

    [Fact]
    public async Task Map_InTheDevelopmentEnvironment_StopsTheHostFromStarting()
    {
        await using var factory = new ErpApiFactory().WithTestEndpoints(CompanyGstRoutes.Map);

        var exception = Assert.IsType<InvalidOperationException>(factory.StartFailure());

        Assert.Contains(EndToEndHost.EnvironmentName, exception.Message, StringComparison.Ordinal);
    }

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client) =>
        client.PostAsync(new Uri(CompanyGstRoutes.ResetsPath, UriKind.Relative), content: null, TestContext.Current.CancellationToken);

    private static async Task<HttpResponseMessage> EnterAsync(HttpClient client, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative)) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", Guid.CreateVersion7().ToString());

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = ErpApiFactory.ForEnvironment(EndToEndHost.EnvironmentName).WithTestEndpoints(CompanyGstRoutes.Map);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}
