using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendEmailAgain;

internal sealed class SendEmailAgainHandler(IEmailLog log) : ICommandHandler<SendEmailAgainCommand, EmailDetails>
{
    public Task<Result<EmailDetails>> HandleAsync(SendEmailAgainCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return log.SendAgainAsync(command.Id, cancellationToken);
    }
}
