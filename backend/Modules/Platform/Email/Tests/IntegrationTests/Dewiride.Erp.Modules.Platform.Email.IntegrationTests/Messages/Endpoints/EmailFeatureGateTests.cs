using System.Net;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class EmailFeatureGateTests(EmailFeatureGateTests.Fixture fixture) : IClassFixture<EmailFeatureGateTests.Fixture>
{
    private const string FeatureDisabled = "feature.disabled";

    [Theory]
    [InlineData("GET", "/delivery")]
    [InlineData("GET", "/messages")]
    [InlineData("POST", "/messages/tests")]
    [InlineData("POST", "/messages/{id}/send-again")]
    public async Task Request_ModuleDisabled_AnswersFeatureDisabled(string method, string route)
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var request = new HttpRequestMessage(new HttpMethod(method), EmailApi.RouteFor(route));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var problem = await EmailApi.AssertProblemAsync(response, HttpStatusCode.NotFound, FeatureDisabled);
        Assert.Contains(EmailModule.FeatureFlag, problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_ModuleDisabled_SendsTheEmailsOfTheOtherModulesAllTheSame()
    {
        var recipient = EmailHost.NewRecipient();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var draft = new EmailDraft("test.emails.sample", $"gated:{Guid.CreateVersion7()}", [recipient], "A sample needs you", new EmailContent("Samples", "A sample needs you", [new EmailParagraph(EmailHost.Text)]));
        var id = (await scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(draft, TestContext.Current.CancellationToken)).Value;

        var outcome = await new EmailDriver(fixture.Factory.Services).SendAsync(id, TestContext.Current.CancellationToken);

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Contains(fixture.Factory.Services.GetRequiredService<TestMailbox>().Sent, email => email.Recipients.Contains(recipient));
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new ErpApiFactory().WithFeature(EmailModule.FeatureFlag, enabled: false);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}
