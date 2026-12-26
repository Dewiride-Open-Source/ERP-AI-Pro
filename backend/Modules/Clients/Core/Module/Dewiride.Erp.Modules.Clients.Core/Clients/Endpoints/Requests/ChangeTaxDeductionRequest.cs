using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;

public sealed record ChangeTaxDeductionRequest(
    [property: Description("What the client takes the company's work for when it deducts income tax at source (TDS) from a payment: technicalServices, professionalServices, contractWork, or nothing when it deducts none.")]
    [property: EnumDataType(typeof(ClientTaxDeduction))]
    ClientTaxDeduction TaxDeduction,
    [property: Description("Version of the client the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(ClientLimits.VersionMaxLength)]
    string? Version);
