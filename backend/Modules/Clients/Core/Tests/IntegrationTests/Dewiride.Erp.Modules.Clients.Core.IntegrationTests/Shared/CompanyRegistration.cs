using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;

// The GST of a client's invoices follows the company's own GST registration, of which there is one, so the tests that enter it
// share one host, run one after another, and each begins with nothing entered.
[CollectionDefinition(Name)]
public sealed class CompanyRegistration : ICollectionFixture<ClientsHost>
{
    public const string Name = "Company GST registration";
}
