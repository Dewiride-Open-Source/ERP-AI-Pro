namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

// What the client takes the company's work for when it deducts income tax at source: fees for technical services, fees for
// professional services, work under a contract, or nothing it deducts tax from.
public enum ClientTaxDeduction
{
    TechnicalServices = 1,
    ProfessionalServices = 2,
    ContractWork = 3,
    Nothing = 4,
}
