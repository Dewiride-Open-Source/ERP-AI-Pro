using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.DeleteLetterOfUndertaking;

internal sealed record DeleteLetterOfUndertakingCommand(string FinancialYear) : ICommand<Guid>;
