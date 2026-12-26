using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeTaxDeduction;

internal sealed record ChangeTaxDeductionCommand(Guid Id, ClientTaxDeduction TaxDeduction, string Version) : ICommand<Guid>;
