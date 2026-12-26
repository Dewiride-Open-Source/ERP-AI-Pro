namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

// The company has one GST registration, so every test that enters, changes or reads it works on the same row: they share one
// host, run one after another, and each begins with nothing entered.
[CollectionDefinition(Name)]
public sealed class CompanyRegistration : ICollectionFixture<FinanceHost>
{
    public const string Name = "Company GST registration";
}
