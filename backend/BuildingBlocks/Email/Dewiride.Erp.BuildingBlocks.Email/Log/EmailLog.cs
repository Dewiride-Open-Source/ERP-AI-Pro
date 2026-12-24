using Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Sorting;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Administration;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Log;

// An email not yet sent stands where its job run stands: it waits until the run gives up or someone stops the run. Sending it
// again puts that same run back, so the email keeps the run it names.
internal sealed class EmailLog(EmailDbContext context, IJobRunStates runs, IJobAdministration jobs, IOptions<EmailOptions> options, EmailFolder folder) : IEmailLog
{
    private static readonly SortableFields<EmailMessage> Sortable = new SortableFields<EmailMessage>()
        .Add("queuedAt", m => m.QueuedAt)
        .Add("sentAt", m => m.SentAt);

    private static readonly FilterableFields<EmailMessage> Filterable = new FilterableFields<EmailMessage>()
        .Add("sent", m => m.SentAt != null, FilterOperators.Equality)
        .Add("queuedAt", m => m.QueuedAt, FilterOperators.Comparable)
        .AddSearch("text", text => m => m.Subject.Contains(text) || m.Recipients.Any(r => r.Name.Contains(text) || r.Address.Contains(text)));

    private static readonly SortRequest NewestFirst = new([new SortTerm("queuedAt", SortDirection.Descending)]);

    public EmailDeliveryDetails GetDelivery()
    {
        var settings = options.Value;

        return settings.Delivery == EmailDelivery.None
            ? new EmailDeliveryDetails(EmailDelivery.None, null, null, null)
            : new EmailDeliveryDetails(settings.Delivery, settings.SenderAddress, settings.SenderName, settings.Delivery == EmailDelivery.Folder ? folder.Path : null);
    }

    public async Task<Result<PagedResult<EmailDetails>>> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sort = (request.Sort.Terms.Count == 0 ? NewestFirst : request.Sort).Resolve(Sortable);
        if (sort.IsFailure)
        {
            return sort.Error!;
        }

        var filter = request.Filter.Resolve(Filterable);
        if (filter.IsFailure)
        {
            return filter.Error!;
        }

        var found = await context.Messages
            .AsNoTracking()
            .ApplyFilter(filter.Value)
            .ApplySort(sort.Value, m => m.Id)
            .ToPagedResultAsync(request.Page, cancellationToken)
            .ConfigureAwait(false);
        var states = await runs.OfAsync([.. found.Items.Where(m => m.SentAt is null).Select(m => m.RunId).OfType<JobRunId>()], cancellationToken).ConfigureAwait(false);

        return found.Map(message => Details(message, StateIn(states, message)));
    }

    public async Task<Result<EmailDetails>> GetAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        var message = await context.Messages.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancellationToken).ConfigureAwait(false);
        if (message is null)
        {
            return EmailErrors.NotFound;
        }

        var states = await runs.OfAsync(message is { SentAt: null, RunId: { } runId } ? [runId] : [], cancellationToken).ConfigureAwait(false);

        return Details(message, StateIn(states, message));
    }

    public async Task<Result<EmailDetails>> SendAgainAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        var message = await context.Messages.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancellationToken).ConfigureAwait(false);
        if (message is null)
        {
            return EmailErrors.NotFound;
        }

        if (message.SentAt is not null || message.RunId is not { } runId)
        {
            return EmailErrors.NotResendable;
        }

        if (options.Value.Delivery == EmailDelivery.None)
        {
            return EmailErrors.NotSetUp;
        }

        var rerun = await jobs.RerunAsync(runId, cancellationToken).ConfigureAwait(false);
        if (rerun.IsFailure)
        {
            return rerun.Error!.Kind is ErrorKind.Conflict or ErrorKind.NotFound ? EmailErrors.NotResendable : rerun.Error;
        }

        return await GetAsync(id, cancellationToken).ConfigureAwait(false);
    }

    private static JobRunState? StateIn(IReadOnlyDictionary<JobRunId, JobRunState> states, EmailMessage message) =>
        message.RunId is { } runId ? states.GetValueOrDefault(runId) : null;

    private static EmailDetails Details(EmailMessage message, JobRunState? run)
    {
        var state = message.SentAt is not null ? EmailState.Sent
            : message.RunId is null || run is { Status: JobRunStatus.Pending or JobRunStatus.Running or JobRunStatus.Failed } ? EmailState.Waiting
            : EmailState.Failed;
        var problem = state == EmailState.Sent ? null
            : run is { Status: JobRunStatus.Cancelled } ? EmailErrors.Stopped
            : run?.LastError;

        return new EmailDetails(
            message.Id,
            message.Kind,
            message.Recipients,
            message.Subject,
            message.Attachments.Count,
            message.QueuedAt,
            state,
            message.SentAt,
            run is { Status: JobRunStatus.Failed } ? run.DueAt : null,
            problem);
    }
}
