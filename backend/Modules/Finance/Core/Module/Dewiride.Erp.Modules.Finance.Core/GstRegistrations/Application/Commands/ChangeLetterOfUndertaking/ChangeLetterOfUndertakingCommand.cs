using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeLetterOfUndertaking;

internal sealed record ChangeLetterOfUndertakingCommand(string FinancialYear, string? Number, string Version) : ICommand<Guid>;
