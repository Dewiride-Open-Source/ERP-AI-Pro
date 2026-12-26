using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;

// Tells the person responsible for a contract that it is about to end, from the day its reminder names until its last day: a morning
// the ERP was not running, or a contract recorded late, still gets its email on the next one. Queueing the same email again changes
// nothing, so each person is told once of a last day, and whoever takes the contract over before it is told too.
internal sealed partial class EngagementReminders(
    CoreDbContext context,
    IPeopleRecords people,
    IPeopleContacts contacts,
    PermissionCatalog permissions,
    IVariantFeatureManagerSnapshot features,
    IEmails emails,
    TimeProvider timeProvider,
    ILogger<EngagementReminders> logger)
{
    public async Task RemindAsync(CancellationToken cancellationToken)
    {
        if (!emails.IsSetUp || !await features.IsEnabledAsync(CoreModule.FeatureFlag, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var due = await DueAsync(cancellationToken).ConfigureAwait(false);
        if (due.Count == 0)
        {
            return;
        }

        var responsible = (await people.RecordsOfAsync([.. due.Select(engagement => engagement.ResponsibleId).Distinct()], cancellationToken).ConfigureAwait(false))
            .ToDictionary(person => person.Id);
        IReadOnlyList<PersonContact>? administrators = null;
        foreach (var engagement in due)
        {
            var person = responsible.GetValueOrDefault(engagement.ResponsibleId);
            if (person is { IsActive: true })
            {
                var mayOpen = permissions.PermissionsOf(person.Roles).Contains(CorePermissions.ReadClients);
                await QueueAsync(EngagementEmailTexts.ToResponsible(engagement, person, mayOpen), engagement, cancellationToken).ConfigureAwait(false);
                continue;
            }

            administrators ??= await contacts.HoldersOfAsync(ErpRole.Administrator, cancellationToken).ConfigureAwait(false);
            if (administrators.Count == 0)
            {
                LogNobody(engagement.Id);
            }

            foreach (var administrator in administrators)
            {
                await QueueAsync(EngagementEmailTexts.ToAdministrator(engagement, administrator, person?.DisplayName), engagement, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<List<EndingEngagement>> DueAsync(CancellationToken cancellationToken)
    {
        var today = IndianStandardTime.Today(timeProvider);
        var ending = await context.Engagements
            .AsNoTracking()
            .Where(e => e.EndsOn >= today && e.ReminderDays != null)
            .Join(
                context.Clients,
                e => e.ClientId,
                c => c.Id,
                (e, c) => new EndingEngagement(e.Id.Value, e.Name, e.EndsOn!.Value, e.ReminderDays!.Value, e.OrderNumber, e.OrderDate, e.ResponsibleId, c.Id.Value, c.LegalName))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. ending.Where(engagement => engagement.EndsOn.AddDays(-engagement.ReminderDays) <= today).OrderBy(engagement => engagement.EndsOn).ThenBy(engagement => engagement.Id)];
    }

    private async Task QueueAsync(EmailDraft draft, EndingEngagement engagement, CancellationToken cancellationToken)
    {
        var queued = await emails.QueueAsync(draft, cancellationToken).ConfigureAwait(false);
        if (queued.Error is { } error)
        {
            LogNotQueued(engagement.Id, error.Code);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nobody was told that the contract {EngagementId} is about to end: the person responsible cannot sign in, and there is no administrator to write to")]
    private partial void LogNobody(Guid engagementId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "An email about the end of the contract {EngagementId} was not queued: {Code}")]
    private partial void LogNotQueued(Guid engagementId, string code);
}
