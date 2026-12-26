using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterLetterOfUndertaking;

internal sealed record EnterLetterOfUndertakingCommand(string FinancialYear, string? Number) : ICommand<Guid>;
