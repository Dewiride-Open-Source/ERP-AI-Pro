using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.Modules.Identity.Users.Contracts.People;

// Roles are the ones the ERP knows of: those it assigns, and Administrator while the person's last sign-in held it.
public sealed record PersonRecord(Guid Id, string DisplayName, string WorkEmail, IReadOnlyList<ErpRole> Roles, bool IsActive);
