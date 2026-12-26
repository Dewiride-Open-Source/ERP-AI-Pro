using System.Globalization;
using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Application.Events;
using Dewiride.Erp.BuildingBlocks.Application.Origins;
using Dewiride.Erp.BuildingBlocks.Attachments;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Configuration.Sources;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Fakes;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Jobs;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Fakes;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;
using Dewiride.Erp.BuildingBlocks.Jobs;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Running;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.Testing.Blob;
using Dewiride.Erp.Testing.Jobs;
using Dewiride.Erp.Testing.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Time.Testing;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

// The emails of a module, in a host that is never started, over the test process's database and blob container: the sample
// context is lent their table, the mail service answers what the test scripts, and the clock is the test's. Every host of the
// process shares the table, so a test hands over and runs its own emails by their ids; only a test of the relay's own passes also
// hands over whatever the collection's earlier tests left waiting.
internal sealed class EmailsDatabase : IAsyncDisposable
{
    public const string Kind = "test.emails.sample";

    public const string WebOrigin = "https://erp.example.com";

    public static readonly EmailSender Sender = new("Test ERP", "erp@example.com");

    public static readonly EmailRecipient Asha = new("Asha Rao", "asha@example.com");

    private static readonly SemaphoreSlim MigrationGate = new(1, 1);

    private static bool _migrated;

    private readonly IHost _host;

    private EmailsDatabase(IHost host)
    {
        _host = host;
    }

    public IServiceProvider Services => _host.Services;

    public FakeTimeProvider Clock => Services.GetRequiredService<FakeTimeProvider>();

    public ScriptedMailService MailService => Services.GetRequiredService<ScriptedMailService>();

    public EmailRelay Relay => Services.GetRequiredService<EmailRelay>();

    public ApplicationLifetime Lifetime => (ApplicationLifetime)Services.GetRequiredService<IHostApplicationLifetime>();

    public static async Task<EmailsDatabase> CreateAsync(EmailDelivery delivery = EmailDelivery.Microsoft365, DateTimeOffset? start = null, Action<IServiceCollection>? configure = null)
    {
        var emails = new EmailsDatabase(Build(delivery, start ?? JobsDatabase.DefaultStart, configure));
        await emails.MigrateOnceAsync();

        return emails;
    }

    public static string NewKey() => $"test:{Guid.CreateVersion7()}";

    public static EmailDraft Draft(string? key = null) =>
        new(Kind, key ?? NewKey(), [Asha], "A sample needs you", new EmailContent("Samples", "A sample needs you", [new EmailParagraph("Please look at it."), new EmailButton("Open the sample", "/samples/7")]));

    public async Task<Result<TResult>> RunUnitAsync<TResult>(Func<SampleDbContext, IEmails, CancellationToken, Task<Result<TResult>>> body)
    {
        ArgumentNullException.ThrowIfNull(body);

        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        var emails = scope.ServiceProvider.GetRequiredService<IEmails>();

        return await EfUnitOfWork.RunAsync(
            context,
            scope.ServiceProvider.GetRequiredService<DomainEventDispatcher>(),
            scope.ServiceProvider.GetRequiredService<UnitOfWorkSignal>(),
            token => body(context, emails, token),
            TestContext.Current.CancellationToken);
    }

    public Task<Result<EmailMessageId>> QueueInAUnitAsync(EmailDraft draft) => RunUnitAsync((context, emails, token) => emails.QueueAsync(context, draft, token));

    public async Task<Result<EmailMessageId>> QueueAsync(EmailDraft draft)
    {
        await using var scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(draft, TestContext.Current.CancellationToken);
    }

    public async Task<JobRunId> HandOverAsync(EmailMessageId id)
    {
        await Relay.HandOverAsync(id, TestContext.Current.CancellationToken);

        return (await EmailAsync(id)).RunId ?? throw new InvalidOperationException($"The email {id.Value} was not handed over.");
    }

    public Task<JobRunOutcome> RunAsync(JobRunId runId) => new JobRunnerDriver(Services).RunAsync(runId, TestContext.Current.CancellationToken);

    public async Task<(EmailMessageId Email, JobRunId Run, JobRunOutcome Outcome)> QueueAndRunAsync(EmailDraft? draft = null)
    {
        var id = (await QueueAsync(draft ?? Draft())).Value;
        var run = await HandOverAsync(id);

        return (id, run, await RunAsync(run));
    }

    public async Task<AttachmentId> UploadAsync(string fileName, string contentType, byte[] content)
    {
        await using var scope = Services.CreateAsyncScope();
        using var stream = new MemoryStream(content, writable: false);
        var uploaded = await scope.ServiceProvider.GetRequiredService<IAttachmentService>().UploadAsync(new AttachmentUpload(fileName, contentType, stream, Record: null), TestContext.Current.CancellationToken);

        return uploaded.Value.Id;
    }

    public async Task DeleteFileAsync(AttachmentId id)
    {
        await using var scope = Services.CreateAsyncScope();

        Assert.True((await scope.ServiceProvider.GetRequiredService<IAttachmentService>().DeleteAsync(id, record: null, TestContext.Current.CancellationToken)).IsSuccess);
    }

    public async Task<T> LogAsync<T>(Func<IEmailLog, CancellationToken, Task<T>> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        await using var scope = Services.CreateAsyncScope();

        return await read(scope.ServiceProvider.GetRequiredService<IEmailLog>(), TestContext.Current.CancellationToken);
    }

    public async Task<T> QueryAsync<T>(Func<EmailDbContext, CancellationToken, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var scope = Services.CreateAsyncScope();

        return await query(scope.ServiceProvider.GetRequiredService<EmailDbContext>(), TestContext.Current.CancellationToken);
    }

    public async Task<T> QueryJobsAsync<T>(Func<JobsDbContext, CancellationToken, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var scope = Services.CreateAsyncScope();

        return await query(scope.ServiceProvider.GetRequiredService<JobsDbContext>(), TestContext.Current.CancellationToken);
    }

    public Task<EmailMessage> EmailAsync(EmailMessageId id) =>
        QueryAsync((context, token) => context.Messages.AsNoTracking().SingleAsync(m => m.Id == id, token));

    public Task<List<EmailMessage>> EmailsOfAsync(string key) =>
        QueryAsync((context, token) => context.Messages.AsNoTracking().Where(m => m.Kind == Kind && m.Key == key).ToListAsync(token));

    public Task<List<JobRun>> RunsOfAsync(EmailMessageId id) =>
        QueryJobsAsync((context, token) =>
        {
            var key = EmailRelay.KeyOf(id);

            return context.Runs.AsNoTracking().Where(r => r.IdempotencyKey == key).ToListAsync(token);
        });

    public async ValueTask DisposeAsync()
    {
        if (_host is IAsyncDisposable disposable)
        {
            await disposable.DisposeAsync();
        }
        else
        {
            _host.Dispose();
        }
    }

    private async Task MigrateOnceAsync()
    {
        await MigrationGate.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            if (!_migrated)
            {
                await Services.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);
                _migrated = true;
            }
        }
        finally
        {
            MigrationGate.Release();
        }
    }

    // What a host composes to queue emails and run the jobs that send them, once it has its persistence, its clock and its actor.
    public static void AddTo(HostApplicationBuilder builder, EmailDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            [$"{AttachmentsOptions.SectionName}:{nameof(AttachmentsOptions.EmulatorHost)}"] = BlobTestContainer.Current.EmulatorHost,
            [$"{AttachmentsOptions.SectionName}:{nameof(AttachmentsOptions.ContainerName)}"] = BlobTestContainer.Current.ContainerName,
            [$"{AttachmentsOptions.SectionName}:{nameof(AttachmentsOptions.EncryptionKey)}"] = $"emails:{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}",
            [$"{EmailOptions.SectionName}:{nameof(EmailOptions.Delivery)}"] = delivery.ToString().ToLower(CultureInfo.InvariantCulture),
            [$"{EmailOptions.SectionName}:{nameof(EmailOptions.SenderAddress)}"] = Sender.Address,
            [$"{EmailOptions.SectionName}:{nameof(EmailOptions.SenderName)}"] = Sender.Name,
            ["Erp:Platform:Identity:WebOrigin"] = WebOrigin,
        });
        builder.Services.AddMetrics();
        builder.Services.AddSingleton(new JobRunnerInstance("runner-a"));
        builder.Services.AddSingleton<ScriptedMailService>();
        builder.Services.AddSingleton<IEmailTransport>(provider => provider.GetRequiredService<ScriptedMailService>());
        builder.AddErpAttachments();
        builder.AddErpJobs();
        builder.AddErpJobRunner();
        builder.AddErpEmail();
    }

    private static IHost Build(EmailDelivery delivery, DateTimeOffset start, Action<IServiceCollection>? configure)
    {
        var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            [ErpConfigurationSourceResolver.SourceSetting] = ErpConfigurationSourceResolver.InMemorySource,
            [$"{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.ConnectionString)}"] = SqlTestDatabase.Current.ConnectionString,
        });
        var clock = new FakeTimeProvider(start);
        builder.Services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Debug));
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton(clock);
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddSingleton<TestActorContext>();
        builder.Services.AddSingleton<IActorContext>(provider => provider.GetRequiredService<TestActorContext>());
        builder.Services.AddScoped<IRequestOrigin, TestRequestOrigin>();
        builder.Services.AddErpPersistenceCore();
        builder.Services.AddModuleDbContext<SampleDbContext>(SampleDbContext.SchemaName);
        builder.Services.AddScoped<DomainEventDispatcher>();
        AddTo(builder, delivery);
        configure?.Invoke(builder.Services);

        return builder.Build();
    }
}
