using System.Net;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.EndToEnd;
using Dewiride.Erp.Testing.EndToEnd.Email;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Host.Api.IntegrationTests.EndToEnd;

public sealed class EmailRoutesTests(EmailRoutesTests.Fixture fixture) : IClassFixture<EmailRoutesTests.Fixture>
{
    [Fact]
    public async Task PostMessage_KnownSeed_QueuesTheEmailAndAnswersItsIdInThisShape()
    {
        using var anonymous = fixture.Factory.CreateClient();
        var address = NewAddress();

        using var response = await PostAsync(anonymous, EmailRoutes.MessagesPath, new { recipientName = "Asha Rao", recipientAddress = address, subject = "A sample needs you" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["id"], body.RootElement.EnumerateObject().Select(member => member.Name));
        var email = await EmailAsync(body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal((EmailRoutes.Kind, "A sample needs you", EmailState.Waiting), (email.Kind, email.Subject, email.State));
        Assert.Equal([new EmailRecipient("Asha Rao", address)], email.Recipients);
    }

    [Theory]
    [InlineData(null, EmailState.Sent, null)]
    [InlineData("taken", EmailState.Sent, null)]
    [InlineData("rejected", EmailState.Failed, "email.rejected")]
    [InlineData("senderRefused", EmailState.Waiting, "email.sender-refused")]
    public async Task PostDeliveries_AnswerOfTheMailService_LeavesTheDueEmailsOfTheAddressThatWay(string? answer, EmailState state, string? problem)
    {
        using var anonymous = fixture.Factory.CreateClient();
        var address = NewAddress();
        var first = await QueueAsync(anonymous, address);
        var second = await QueueAsync(anonymous, address);
        var other = await QueueAsync(anonymous, NewAddress());

        using var response = await PostAsync(anonymous, EmailRoutes.DeliveriesPath, new { recipientAddress = address, answer });

        Assert.Equal([first, second], await DeliveredAsync(response));
        foreach (var id in new[] { first, second })
        {
            var email = await EmailAsync(id);
            Assert.Equal((state, problem), (email.State, email.Problem?.Code));
            Assert.Equal(answer == "senderRefused", email.NextTryAt is not null);
        }

        var untouched = await EmailAsync(other);
        Assert.Equal(EmailState.Waiting, untouched.State);
        Assert.Null(untouched.Problem);
    }

    [Fact]
    public async Task PostDeliveries_AfterARefusal_TakesTheNextEmailAndLeavesTheOneThatWaitsForItsNextTry()
    {
        using var anonymous = fixture.Factory.CreateClient();
        var address = NewAddress();
        var refused = await QueueAsync(anonymous, address);
        using var refusal = await PostAsync(anonymous, EmailRoutes.DeliveriesPath, new { recipientAddress = address, answer = "senderRefused" });
        var next = await QueueAsync(anonymous, address);

        using var response = await PostAsync(anonymous, EmailRoutes.DeliveriesPath, new { recipientAddress = address });

        Assert.Equal([refused], await DeliveredAsync(refusal));
        Assert.Equal([next], await DeliveredAsync(response));
        Assert.Equal((EmailState.Waiting, EmailState.Sent), ((await EmailAsync(refused)).State, (await EmailAsync(next)).State));
        Assert.Single(fixture.Factory.Services.GetRequiredService<TestMailbox>().Sent, sent => sent.Recipients.Any(recipient => recipient.Address == address));
    }

    [Fact]
    public async Task PostMessage_FieldsNoEmailCouldHave_Answers400ForEach()
    {
        using var anonymous = fixture.Factory.CreateClient();

        using var response = await PostAsync(anonymous, EmailRoutes.MessagesPath, new { recipientName = " ", recipientAddress = "asha" });

        Assert.Equal(["recipientAddress", "recipientName", "subject"], await ErrorKeysAsync(response));
    }

    [Fact]
    public async Task PostDeliveries_WithoutAnAddress_Answers400()
    {
        using var anonymous = fixture.Factory.CreateClient();

        using var response = await PostAsync(anonymous, EmailRoutes.DeliveriesPath, new { answer = "taken" });

        Assert.Equal(["recipientAddress"], await ErrorKeysAsync(response));
    }

    [Fact]
    public async Task Map_InTheDevelopmentEnvironment_StopsTheHostFromStarting()
    {
        await using var factory = new ErpApiFactory().WithTestEndpoints(EmailRoutes.Map);

        var exception = Assert.IsType<InvalidOperationException>(factory.StartFailure());

        Assert.Contains(EndToEndHost.EnvironmentName, exception.Message, StringComparison.Ordinal);
    }

    private static string NewAddress() => $"asha.{Guid.CreateVersion7():N}@example.com";

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync(new Uri(path, UriKind.Relative), body, TestContext.Current.CancellationToken);

    private static async Task<Guid> QueueAsync(HttpClient client, string address)
    {
        using var response = await PostAsync(client, EmailRoutes.MessagesPath, new { recipientName = "Asha Rao", recipientAddress = address, subject = "A sample needs you" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var queued = await response.Content.ReadFromJsonAsync<EmailSeedResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(queued);

        return queued.Id;
    }

    private static async Task<IReadOnlyList<Guid>> DeliveredAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var delivered = await response.Content.ReadFromJsonAsync<EmailDeliveriesResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(delivered);

        return delivered.Ids;
    }

    private static async Task<IReadOnlyList<string>> ErrorKeysAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);

        return [.. problem!.Errors.Keys.Order(StringComparer.Ordinal)];
    }

    private async Task<EmailDetails> EmailAsync(Guid id)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var email = await scope.ServiceProvider.GetRequiredService<IEmailLog>().GetAsync(EmailMessageId.From(id), TestContext.Current.CancellationToken);
        Assert.True(email.IsSuccess, email.Error?.Code);

        return email.Value;
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = ErpApiFactory.ForEnvironment(EndToEndHost.EnvironmentName).WithTestEndpoints(EmailRoutes.Map);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}
