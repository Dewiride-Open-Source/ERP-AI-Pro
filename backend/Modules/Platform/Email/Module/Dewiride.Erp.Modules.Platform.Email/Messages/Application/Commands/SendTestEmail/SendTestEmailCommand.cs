using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendTestEmail;

internal sealed record SendTestEmailCommand : ICommand<EmailDetails>;
