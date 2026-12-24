using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendEmailAgain;

internal sealed record SendEmailAgainCommand(EmailMessageId Id) : ICommand<EmailDetails>;
