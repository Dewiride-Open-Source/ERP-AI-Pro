using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

// A client as somebody adds it: its details and, when that is known already, what it deducts tax for.
internal sealed record NewClient(ClientInput Details, ClientTaxDeduction? TaxDeduction)
{
    public Result<Client> Create(ClientProfile profile)
    {
        var client = Client.Create(profile);
        if (TaxDeduction is not { } deduction)
        {
            return client;
        }

        var withheld = client.Withhold(ClientTaxDeductions.ToWithheldTax(deduction));

        return withheld.IsFailure ? withheld.Error! : client;
    }
}
