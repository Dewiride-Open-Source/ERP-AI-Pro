using System.Net;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class DeliveryEndpointTests
{
    [Fact]
    public async Task GetDelivery_ErpThatSendsThroughMicrosoft365_AnswersItsSenderInThisShape()
    {
        await using var factory = new ErpApiFactory();
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);

        using var response = await client.GetAsync(EmailApi.DeliveryPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["delivery", "senderAddress", "senderName", "folder"], body.RootElement.EnumerateObject().Select(member => member.Name));
        Assert.Equal("microsoft365", body.RootElement.GetProperty("delivery").GetString());
        Assert.Equal((TestMailbox.Address, TestMailbox.Name), (body.RootElement.GetProperty("senderAddress").GetString(), body.RootElement.GetProperty("senderName").GetString()));
        Assert.Equal(JsonValueKind.Null, body.RootElement.GetProperty("folder").ValueKind);
    }

    [Fact]
    public async Task GetDelivery_ErpThatWritesFiles_AnswersTheirFolderToo()
    {
        await using var factory = new ErpApiFactory().WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.Folder));

        var delivery = await DeliveryAsync(factory);

        Assert.Equal((EmailDelivery.Folder, TestMailbox.Address), (delivery.Delivery, delivery.SenderAddress));
        Assert.False(string.IsNullOrWhiteSpace(delivery.Folder));
    }

    [Fact]
    public async Task GetDelivery_ErpNotSetUpToSendEmails_AnswersNoSender()
    {
        await using var factory = new ErpApiFactory().WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.None));

        Assert.Equal(new EmailDeliveryResponse(EmailDelivery.None, null, null, null), await DeliveryAsync(factory));
    }

    private static async Task<EmailDeliveryResponse> DeliveryAsync(ErpApiFactory factory)
    {
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);
        using var response = await client.GetAsync(EmailApi.DeliveryPath, TestContext.Current.CancellationToken);

        return await EmailApi.ReadAsync<EmailDeliveryResponse>(response, HttpStatusCode.OK);
    }
}
