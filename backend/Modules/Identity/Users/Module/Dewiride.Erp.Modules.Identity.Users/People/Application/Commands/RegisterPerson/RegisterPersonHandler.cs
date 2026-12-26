using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.People.Application.Commands.RegisterPerson;

internal sealed class RegisterPersonHandler(UsersDbContext context) : ICommandHandler<RegisterPersonCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterPersonCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var registered = User.Register(
            command.DisplayName,
            command.WorkEmail,
            command.EmployeeCode,
            command.PhoneNumber,
            command.DateOfJoining,
            PersonRoles.ToErpRoles(command.Roles));
        if (registered.IsFailure)
        {
            return registered.Error!;
        }

        if (!await WorkEmailLock.TryAcquireAsync(context, cancellationToken).ConfigureAwait(false))
        {
            return WorkEmailLock.Busy;
        }

        var user = registered.Value;
        if (await context.Users.AnyAsync(u => u.WorkEmail == user.WorkEmail, cancellationToken).ConfigureAwait(false))
        {
            return UserErrors.WorkEmailTaken;
        }

        if (user.EmployeeCode is { } code && await context.Users.AnyAsync(u => u.EmployeeCode == code, cancellationToken).ConfigureAwait(false))
        {
            return UserErrors.EmployeeCodeTaken;
        }

        context.Users.Add(user);

        return user.Id.Value;
    }
}
