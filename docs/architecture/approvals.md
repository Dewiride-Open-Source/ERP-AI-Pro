# Approvals

In one paragraph: a module declares each kind of approval it needs (ordered steps, each decided by the asker's manager or by a built-in role, and the working days each step has); it submits a request inside the command that changes its record, so the record and its request commit together; the request waits for each step in turn on `/platform/approvals`, where the person it waits for (or any administrator, in their place) approves it, sends it back or rejects it, and the asker may withdraw it while it waits; each decision runs in one transaction on the module's own context together with the module's outcome, so the record moves with the request or nothing changes; whoever a step waits for gets an email when it starts to wait, and another on the working mornings it is due or late ([ADR-0068](../adr/0068-approvals-requests-in-the-asking-modules-transaction-ordered-steps-by-manager-or-role-decided-with-the-modules-outcome-and-one-inbox.md)).

| Part | Where | What it does |
|---|---|---|
| Building block | `backend/BuildingBlocks/Approvals` (`AddErpApprovals()`, called by `AddErpPlatform` after `AddErpNumbering()` for every host) | the catalogue of kinds, `IApprovals` (submit, withdraw, status), `IApprovalDecisions`, `IApprovalInbox`, `IApprovalAdministration`, the ports `IReportingManagers` and `IApproverContacts`, the routing, which a module may replace, and the working days, the emails to approvers (`Reminding/`), `ApprovalsDbContext` (schema `platform_approvals`) |
| Module | `backend/Modules/Platform/Approvals` (schema `null`, flag `Erp.Modules.Platform.Approvals`) | the routes under `/api/platform/approvals`, their handlers, `UsersReportingManagers`, which answers `IReportingManagers` from `Identity.Users.Contracts.IReportingLines`, and `UsersApproverContacts`, which answers `IApproverContacts` from `Identity.Users.Contracts.IPeopleContacts` |
| Identity contracts | `Identity.Users.Contracts` `Positions/IReportingLines` and `People/IPeopleContacts` | a person's managers on a date, nearest first, from their positions (ADR-0042); the name and work email of people by their object ids, and of the holders of a role |
| Web | `frontend/apps/web/src/features/platform/approvals`, routes `/platform/approvals` (waiting for me), `/mine`, `/decided`, `/kinds`, `/all` and `/requests/[requestId]` | the lists, the request with its steps, the decision and withdrawal dialogs, the kinds of request with their settings |

A consumer references `BuildingBlocks.Approvals` alone, never `Platform/Approvals`.

## Declaring a kind

```csharp
builder.Services.AddApprovalKind<ExpensesDbContext, BillApprovalOutcomes>(new ApprovalKind(
    Key: "finance.expenses.bill-approval",
    Title: "Bill approval",
    Description: "A vendor bill waits for approval before it is posted to the books.",
    SubjectType: "finance.expenses.bills",
    Steps: [ApprovalStepDefinition.Manager("Manager"), ApprovalStepDefinition.HeldBy("Finance", ErpRole.Finance)],
    WorkingDaysToDecide: 2));
```

The key is three lower-case kebab segments under the module's permission prefix; the subject type is the change key of the record the kind approves; one to five steps with distinct titles, a role step naming `Finance`, `Hr`, `Manager` or `Administrator`; 1 to 30 working days. A malformed or duplicate kind fails when the host is built. `TContext` is the module's own context, which maps the lent tables (`public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();` and `public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();`), and `THandler` a sealed `IApprovalOutcomeHandler` in the module's `Integration` namespace.

## Submitting, withdrawing and the status

- `IApprovals.SubmitAsync(context, kind, subjectId, requestedFor, cancellationToken)` is called last in the command that changes the record, after its own checks, on the context that maps the tables, inside its unit of work. It plans every step (3 below), adds the request and its steps, and answers the request's id and state; while an administrator has switched the kind off it answers approved without a request, and the module applies the approval itself in the same command. A second waiting request for the same kind and record is refused (409 `approval.already-submitted`; the filtered unique index refuses one at the same moment as 409 `concurrency.conflict`).
- `IApprovals.WithdrawAsync(context, kind, subjectId, cancellationToken)` closes the record's waiting request without calling the outcome handler, because the module's command already moves the record. It is the first thing that command does, before it reads its record or takes a lock of its own; withdrawing and submitting again in one unit of work is refused, and neither call may run while a decision runs. A request it finds waiting can close while it waits for that request's lock, and the record be asked for again at once, so it looks again, three times at most, before it answers 409 `concurrency.conflict`.
- `IApprovals.StatusOfAsync(context, kind, subjectId, cancellationToken)` answers the record's latest request (its id, state, the waiting step and its due time), or null.

## The outcome

```csharp
public sealed class BillApprovalOutcomes(ICommandHandler<ApplyBillApprovalCommand, BillState> apply) : IApprovalOutcomeHandler
{
    public Task<Result> HandleAsync(ApprovalOutcome outcome, CancellationToken cancellationToken) => ...;
}
```

When a request reaches a final state on the Approvals page, the block calls the kind's handler inside the decision's transaction on the module's context; the handler runs the module's own command through the pipeline, whose unit of work joins that transaction, and never saves or calls an outside service. A failed `Result` rolls the decision back and is the decider's answer. A handler may refuse `Approved`; it must accept `Returned`, `Rejected` and `Withdrawn`, or a request could be neither decided nor withdrawn. The command checks none of the decider's permissions: whether they may decide is the block's.

## Who decides

Whom each step waits for is settled when the request is submitted, by `DeclaredStepsRouting` as described here unless a module [replaces the routing](#replacing-the-routing).

- A manager step goes to the asker's manager on the day of submission, walking up past a manager who is deactivated, whose record has no Microsoft Entra object id yet (registered by work email and not signed in) or who submitted the request, and to the administrators when nobody is left. A role step goes to every holder of the role, checked against the decider's roles when they decide.
- Nobody decides a request they asked for or submitted, administrators included (403 `approval.own-request`). Any holder of `platform.approvals.requests.decide-any` (administrators) decides any other waiting request in place of its approver, and the step records that. One person may decide two steps of a request.
- Approving moves the request to its next step or approves it; sending back and rejecting need a reason of 1 to 1,000 characters and end the request; every final state is final, and asking again after changes is a new request, the record's earlier requests listed on its page.
- A decision takes the application lock `platform_approvals.<request id>` of its transaction and, on the request read under it, checks that the decider still sees it, then its state and the version the decider saw (409 `approval.not-waiting`, `concurrency.conflict`), so ten people deciding at once leave one decision; a decider whom that decision took out of sight, such as a holder of the role who did not decide, is answered as for an unknown request.

## Replacing the routing

A module decides whom the steps of a request wait for with `services.ReplaceApprovalRouting<TRouting>()` in its `AddServices`, once per host: a second replacement throws, naming both. `IApprovalRouting.PlanAsync` receives an `ApprovalToRoute` (the kind, the record's id, who asked, who submitted, the working days of each step and the day of submission) and answers one `ApprovalStepPlan` per step, in the order the steps are decided: `ForPerson` for one person, by their Microsoft Entra object id, or `ForRole` for every holder of a role.

- **It routes every kind of approval of the host.** One that changes some requests alone injects `DeclaredStepsRouting` and hands it the others, as `HumanResourcesRouting` of the example tree does, which sends a manager's step to Human resources ([composing more modules](composing-more-modules.md)).
- **It runs inside the command that submits, before anything is saved.** A record the routing reads is found on the context of the module that keeps it, and not yet in the database.
- **A plan is settled once.** A request that waits keeps its steps, whatever the routing would answer now.
- **`ApprovalPlanLimits` refuses a plan nobody could decide**: no step or more than five, two steps of one title, a step outside 1 to 30 working days, the role Employee, or the person who asked for or submitted the request. It throws, because the mistake is in the routing's code, and the submission saves nothing.
- **Who may decide stays the block's** (`DecisionRights`): nobody decides a request they asked for or submitted, and administrators decide in place of an approver, whatever the routing answers.
- **The page "Kinds of request" keeps showing what a kind declares.** It and `GET /api/platform/approvals/kinds` answer the declared steps, because a replacement answers per request; whom a request really waits for stands on the request.

## Time

Each step has its kind's working days, captured when the request is submitted; it is due at midnight India time at the end of its last working day, Monday to Friday, public holidays counting as working days until a holiday calendar exists. Lateness is read from the due time and shown (late requests first, marked Late), and no job closes or moves a request.

## Emails to approvers

The ERP writes to the people a request waits for through `IEmails` ([emails](email.md)), one email per person, so nobody reads who else was written to:

| Email | When | Kind and key |
|---|---|---|
| The notice "Approval needed" | as soon as the submission or the decision that started the step has committed | `platform.approvals.step-waiting`, `<step id>:<object id>` |
| The reminder "… need your decision today" | at `Erp:Platform:Approvals:ReminderSchedule` (seeded `0 9 * * 1-5`: 09:00 in India, Monday to Friday), to everyone for whom a request waits that is due by the end of that day or late: those requests, most overdue first, at most 20 of them named, and the number that wait and are not due yet | `platform.approvals.daily-reminder`, `<yyyy-MM-dd>:<object id>` |

- **Whom** (`ApprovalRecipients`): the person the step waits for, or every holder of its role, never the person who asked for or submitted the request, because nobody decides their own. When that leaves nobody whose record lets them sign in, every administrator gets the email instead: the notice says why, and the reminder lists the request among the administrator's own. An administrator is a person whose last sign-in carried the app role `Erp.Admin`, so a role taken away in Microsoft Entra counts here from that person's next sign-in.
- **What it holds**: the kind of request, the record's name, who asked and, when it was someone else, who submitted, the step, its last day and a link to the request. Never a reason or a note of an earlier step, and nothing the record itself does not show in its name, because an email is read outside the ERP.
- **The notice** is the job `platform.approvals.step-notice`, one run per step under the key `step:<step id>`. `ApprovalNoticeSource`, a run source of the job runner ([background jobs](background-jobs.md)), turns each announced step into that run, and a full pass over every waiting step, at the first poll after a start and once an hour, finds the step whose process stopped between the commit and the announcement. The job reads the step again when it runs, so a step decided in the meantime writes to nobody.
- **The reminder** is the recurring job `platform.approvals.daily-reminder`. Running it again the same day writes to nobody twice, because the day and the person are the email's key. A missing or malformed schedule stops the reminder alone.
- **While the ERP is not set up to send emails** (`IEmails.IsSetUp`), **or the flag `Erp.Modules.Platform.Approvals` is off** (`IApproverContacts.AreWrittenToAsync`, because the links open the module's pages), nobody is written to: no run of the notice is made, the reminder queues nothing and no run fails. Once the ERP is set up and the flag is on, the next full pass writes to the approvers of every step that started to wait in between and still waits; the reminders of the mornings in between are not made up for.
- A request of a kind no release declares is passed over, because nobody can decide or withdraw it.
- A person whose work email is not an address is logged and passed over, so the others still get theirs.

## The page and who sees what

`/platform/approvals` lists what waits for the caller (late first), `/mine` what they asked for or submitted, `/decided` what they decided, `/kinds` each kind with its steps and setting (administrators switch a kind off and change its working days there), and `/all`, for administrators, every request. A request's page is visible to its asker, its submitter, anyone who decided one of its steps, anyone its waiting step waits for and holders of `platform.approvals.requests.read-all` (administrators); anyone else is answered as for an unknown request. The earlier requests it lists, all closed, are those the reader asked for, submitted or decided, or every one for a holder of `read-all`, and a request submitted by one of the ERP's jobs names the ERP as its submitter (`submittedByKind` `system`). With the module's flag off, consumers still submit, and nobody can decide or is emailed until it is on again; switching a kind off also removes its maker-checker.

## Records

Requests, steps and kind settings are recorded under `platform.approvals.requests`, `platform.approvals.steps` (filed under their request) and `platform.approvals.kind-settings`; the person who decided is the actor of the request's and the record's change records under one correlation id. Nothing is deleted, and no integration event is published.

## Tests

The building block's unit tests cover the kinds, the state machine, the declared routing, its replacement, the limits of a plan and the working days; its integration tests a replaced routing (`RoutingReplacementTests`) and a sample record (`SampleClaim` on the persistence sample's context) through real pipeline commands, ten deciders at once, the module-side rules and the emails: who gets them, once each, and what they say. The architecture's `LentTableTests` hold every catalogue context's mapping of the tables, and `ApprovalTests` every kind's context, handler and keys. The testing library declares `TestApprovalKinds` (subject type `test.approvals.records`, on `ApprovalsDbContext`), their outcome handlers, `ApprovalRequestSeeder` and `ApprovalEmailDriver`, which emails everyone a request waits for in a host whose job loop does not run; the end-to-end host submits a test kind's request for the calling session's person at `POST /api/__test/approvals/requests` (Testing only; `subjectId` asks again for a record whose request closed, `submittedWorkingDaysAgo` back-dates one so it is late), and the Playwright specs take a kind per project, theme and scenario (`approvalKind`, next to `numberingKind`).
