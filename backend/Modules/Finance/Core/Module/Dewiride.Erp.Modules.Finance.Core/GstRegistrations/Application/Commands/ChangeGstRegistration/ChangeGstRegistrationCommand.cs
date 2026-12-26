using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeGstRegistration;

internal sealed record ChangeGstRegistrationCommand(string? Gstin, string Version) : ICommand<Guid>;
