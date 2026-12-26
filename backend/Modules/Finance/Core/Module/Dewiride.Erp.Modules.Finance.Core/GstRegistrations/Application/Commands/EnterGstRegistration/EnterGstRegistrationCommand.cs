using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterGstRegistration;

internal sealed record EnterGstRegistrationCommand(string? Gstin) : ICommand<Guid>;
