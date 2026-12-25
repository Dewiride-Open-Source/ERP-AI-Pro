using Dewiride.Erp.BuildingBlocks.Approvals.Administration;
using Dewiride.Erp.BuildingBlocks.Approvals.Deciding;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Inbox;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Approvals.Submitting;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.BuildingBlocks.Approvals;

// The people's reporting lines and work emails are a module's, so a module answers for them: IReportingManagers, which the routing
// asks for only when a step goes to a manager, and IApproverContacts, which the job runner asks for to email approvers. The declared
// steps' routing is registered under its own type too, so a routing that replaces it can ask it for the requests it leaves alone.
public static class ApprovalsRegistration
{
    public static IHostApplicationBuilder AddErpApprovals(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<ApprovalsDbContext>(ApprovalsDbContext.SchemaName);
        builder.Services.TryAddSingleton(provider => new ApprovalKindCatalog(provider.GetServices<ApprovalKindRegistration>()));
        builder.Services.TryAddScoped<DeclaredStepsRouting>();
        builder.Services.TryAddScoped<IApprovalRouting, DeclaredStepsRouting>();
        builder.Services.TryAddScoped<IApprovals, RecordApprovals>();
        builder.Services.TryAddScoped<IApprovalInbox, ApprovalInbox>();
        builder.Services.TryAddScoped<IApprovalDecisions, ApprovalDecisions>();
        builder.Services.TryAddScoped<IApprovalAdministration, ApprovalAdministration>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordNames, ApprovalRecordNames>());
        builder.Services.AddOptions<ApprovalRemindingOptions>().BindConfiguration(ApprovalRemindingOptions.SectionName);
        builder.Services.TryAddScoped<ApprovalRecipients>();
        builder.Services.TryAddScoped<ApprovalReminders>();
        builder.Services.AddJob<StepNoticeJob, StepNotice>(StepNoticeJob.Definition);
        builder.Services.AddRecurringJob<DailyReminderJob, ApprovalRemindingOptions>(DailyReminderJob.Definition, options => options.ReminderSchedule);
        builder.Services.AddJobRunSource<ApprovalNoticeSource>();

        return builder;
    }
}
