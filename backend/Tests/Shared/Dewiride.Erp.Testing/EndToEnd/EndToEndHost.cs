using Dewiride.Erp.BuildingBlocks.Endpoints.RateLimiting;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Testing.Approvals;
using Dewiride.Erp.Testing.Blob;
using Dewiride.Erp.Testing.EndToEnd.Approvals;
using Dewiride.Erp.Testing.EndToEnd.Email;
using Dewiride.Erp.Testing.EndToEnd.Finance;
using Dewiride.Erp.Testing.EndToEnd.Jobs;
using Dewiride.Erp.Testing.EndToEnd.Numbering;
using Dewiride.Erp.Testing.EndToEnd.OwnRecord;
using Dewiride.Erp.Testing.Jobs;
using Dewiride.Erp.Testing.Numbering;
using Dewiride.Erp.Testing.Sql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using HostModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.Testing.EndToEnd;

// The API Playwright starts: the API a host test builds, with the test identity provider, the test header scheme, the persona
// sign-in, the routes that add people to the test directory and switch its refusal of the application's token, the route that
// holds a person's own record back, two recurring test jobs of its own and the routes that seed job runs and the schedule rows
// of those jobs, kinds of document of its own to number and the routes that take their numbers and remove their numbering,
// kinds of approval of its own and the route that submits their requests, the routes that queue emails and have them delivered,
// and the route that removes the company's GST registration, listening on a port, on a database and a blob container of its own,
// so a run reaches neither Azure nor Microsoft Entra ID and leaves the developer's data alone. Playwright stops its servers on
// Windows by killing them, which leaves their database and container behind, so every start removes those whose host has gone,
// the session lock on the database and the lease on the container having ended with its process, once they are older than
// LeftoverAge. Every browser project's requests and every call of the web servers reach the API from loopback, one anonymous rate
// limit partition, so the host allows anonymous callers ten times the default. It is given the schedules the store seeds, for the
// jobs page to show; like every test host it runs no job loop, so no job ever runs on its own.
public static class EndToEndHost
{
    public const string EnvironmentName = "Testing";

    public const string DatabaseNamePrefix = "ErpAiProE2E_";

    public const string ContainerNamePrefix = "erpe2e-";

    public const string AnonymousPermitLimit = "6000";

    public static TimeSpan LeftoverAge { get; } = TimeSpan.FromMinutes(10);

    public static Task RunAsync(string[] args, Func<string, string?> environmentVariable) =>
        RunAsync<Program, ErpApiFactory>(args, environmentVariable, HostModules.All, ErpApiFactory.ForEnvironment);

    public static async Task RunAsync<TEntryPoint, TFactory>(
        string[] args,
        Func<string, string?> environmentVariable,
        IReadOnlyList<IModule> modules,
        Func<string, TFactory> factoryFor)
        where TEntryPoint : class
        where TFactory : ApiFactory<TEntryPoint, TFactory>
    {
        ArgumentNullException.ThrowIfNull(factoryFor);

        var settings = EndToEndHostSettings.Read(args, environmentVariable);

        // WebApplicationFactory reads the API's content root from MvcTestingAppManifest.json in the current directory, which a
        // test runner sets to the output directory and dotnet run leaves wherever it was started.
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        await using var database = SqlTestDatabase.WithNamePrefix(modules, DatabaseNamePrefix, LeftoverAge);
        await database.InitializeAsync();
        await using var container = BlobTestContainer.WithNamePrefix(ContainerNamePrefix, LeftoverAge);
        await container.InitializeAsync();
        await using var factory = factoryFor(EnvironmentName)
            .WithConfiguration(ErpApiFactory.IdentityWebOriginKey, settings.WebOrigin)
            .WithConfiguration($"{RateLimitingOptions.SectionName}:{nameof(RateLimitingOptions.AnonymousPermitLimit)}", AnonymousPermitLimit)
            .WithSeededSchedules()
            .WithTestServices(EndToEndJobs.Register)
            .WithTestServices(TestNumberedDocuments.Register)
            .WithTestServices(TestApprovalKinds.Register)
            .WithTestServices(OwnRecordHold.Register)
            .WithTestEndpoints(PersonaSignIn.Map)
            .WithTestEndpoints(DirectoryPeople.Map)
            .WithTestEndpoints(DirectoryApplicationAccess.Map)
            .WithTestEndpoints(OwnRecordHold.Map)
            .WithTestEndpoints(JobRuns.Map)
            .WithTestEndpoints(JobSchedules.Map)
            .WithTestEndpoints(NumberingRoutes.Map)
            .WithTestEndpoints(ApprovalRoutes.Map)
            .WithTestEndpoints(EmailRoutes.Map)
            .WithTestEndpoints(CompanyGstRoutes.Map);
        factory.UseKestrel(settings.Port);
        factory.StartServer();

        var stopping = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = factory.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.Register(() => stopping.TrySetResult());
        await stopping.Task;
    }
}
