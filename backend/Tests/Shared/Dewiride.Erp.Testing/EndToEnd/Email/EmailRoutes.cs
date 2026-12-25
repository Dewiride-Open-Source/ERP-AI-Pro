using System.Net;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Testing.EndToEnd.Email;

// The end-to-end host runs no job runner, so an email waits there until a spec has it delivered. The messages route queues an email
// to an address the spec chooses, and the deliveries route hands every email that is due to that address to the test mailbox, which
// takes it, rejects it for good or does not let the ERP send yet, as the spec says; an email that waits for its next try is not due
// and stays as it is. Specs that run side by side choose addresses of their own and so leave each other's emails alone. Like the
// other test routes, these are the test host's own: anonymous, taking no antiforgery token whether or not the request carries a
// session, and mapped only in the Testing environment.
public static class EmailRoutes
{
    public const string MessagesPath = "/api/__test/email/messages";

    public const string DeliveriesPath = "/api/__test/email/deliveries";

    public const string Kind = "test.emails.end-to-end";

    public const string Text = "This is the text of a test email, which no page shows.";

    public static void Map(IEndpointRouteBuilder routes)
    {
        ArgumentNullException.ThrowIfNull(routes);

        var environment = routes.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!environment.IsEnvironment(EndToEndHost.EnvironmentName))
        {
            throw new InvalidOperationException(
                $"Anyone can queue emails here, so the routes are mapped only in the {EndToEndHost.EnvironmentName} environment; this host runs in {environment.EnvironmentName}.");
        }

        routes.MapPost(MessagesPath, QueueAsync).AllowAnonymous().DisableAntiforgery();
        routes.MapPost(DeliveriesPath, DeliverAsync).AllowAnonymous().DisableAntiforgery();
    }

    private static async Task<Results<Ok<EmailSeedResponse>, ValidationProblem, ProblemHttpResult>> QueueAsync(EmailSeed seed, IEmails emails, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(seed.RecipientName))
        {
            errors["recipientName"] = ["Name the person the email goes to."];
        }

        if (!EmailAddresses.IsWellFormed(seed.RecipientAddress))
        {
            errors["recipientAddress"] = ["Give the address the email goes to, one of the spec's own."];
        }

        if (string.IsNullOrWhiteSpace(seed.Subject))
        {
            errors["subject"] = ["Give the email a subject."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var draft = new EmailDraft(
            Kind,
            Guid.CreateVersion7().ToString(),
            [new EmailRecipient(seed.RecipientName!, seed.RecipientAddress!)],
            seed.Subject!,
            new EmailContent("Samples", seed.Subject!, [new EmailParagraph(Text)]));
        var queued = await emails.QueueAsync(draft, cancellationToken).ConfigureAwait(false);

        return queued.IsSuccess ? TypedResults.Ok(new EmailSeedResponse(queued.Value.Value)) : queued.Error!.ToProblem();
    }

    private static async Task<Results<Ok<EmailDeliveriesResponse>, ValidationProblem, ProblemHttpResult>> DeliverAsync(
        EmailDeliveries deliveries,
        IEmailLog log,
        TestMailbox mailbox,
        HttpContext context)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!EmailAddresses.IsWellFormed(deliveries.RecipientAddress))
        {
            errors["recipientAddress"] = ["Give the address whose emails are delivered."];
        }

        if (deliveries.Answer is { } answer && !Enum.IsDefined(answer))
        {
            errors["answer"] = ["Say whether the mail service answers taken, rejected or senderRefused."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var address = deliveries.RecipientAddress!;
        var request = ListRequest.Parse(page: null, PageRequest.MaxPageSize, "queuedAt:asc", $"text:contains:{Uri.EscapeDataString(address)};sent:eq:false");
        var listed = await log.ListAsync(request.Value, context.RequestAborted).ConfigureAwait(false);
        if (listed.IsFailure)
        {
            return listed.Error!.ToProblem();
        }

        var due = listed.Value.Items
            .Where(email => email is { State: EmailState.Waiting, NextTryAt: null } && email.Recipients.Any(recipient => string.Equals(recipient.Address, address, StringComparison.OrdinalIgnoreCase)))
            .Select(email => email.Id)
            .ToList();
        await HandOverAsync(context.RequestServices, mailbox, due, address, deliveries.Answer ?? MailServiceAnswer.Taken, context.RequestAborted).ConfigureAwait(false);

        return TypedResults.Ok(new EmailDeliveriesResponse([.. due.Select(id => id.Value)]));
    }

    private static async Task HandOverAsync(IServiceProvider services, TestMailbox mailbox, IReadOnlyList<EmailMessageId> due, string address, MailServiceAnswer answer, CancellationToken cancellationToken)
    {
        if (answer != MailServiceAnswer.Taken)
        {
            mailbox.Refuse(address, answer == MailServiceAnswer.Rejected ? HttpStatusCode.BadRequest : HttpStatusCode.Forbidden, TestMailbox.AccessDeniedCode);
        }

        try
        {
            await SendOutsideTheRequest(services, due, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            mailbox.TakeAgain(address);
        }
    }

    // A job runs as the system and refuses any other actor. The request, whose caller is the actor, flows into the code it calls, so
    // the attempts run on a flow of their own.
    private static Task SendOutsideTheRequest(IServiceProvider services, IReadOnlyList<EmailMessageId> due, CancellationToken cancellationToken)
    {
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(
                async () =>
                {
                    foreach (var id in due)
                    {
                        await new EmailDriver(services).SendAsync(id, cancellationToken).ConfigureAwait(false);
                    }
                },
                cancellationToken);
        }
    }
}
