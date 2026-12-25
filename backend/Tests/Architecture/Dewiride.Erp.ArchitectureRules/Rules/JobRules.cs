using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Subscribing;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules;

// A job is no service, so a constructor that asks for a service the API does not compose would fail only when the runner builds
// the job for an attempt; the activation here is the runner's own, in a scope of the API host, so such a job fails the build. A
// delivery job builds its subscriber the same way when it runs, so the subscriber is built here as well.
public class JobRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private const string OneSentence = @"\A[A-Z][^.!?\r\n]*\.\z";

    [Fact]
    public async Task Jobs_CanEveryOneBeActivatedInTheApiHost()
    {
        var jobs = Registrations();

        var failures = await ActivationProblemsAsync(jobs.Select(registration => (registration.Name, registration.JobType)));

        Assert.NotEmpty(jobs);
        AssertNone(failures);
    }

    [Fact]
    public void JobNames_AreUniqueAndUseTheirOwnersPrefix()
    {
        var jobs = Registrations();

        Assert.NotEmpty(jobs);
        Assert.All(jobs, registration => Assert.True(JobNames.IsWellFormed(registration.Name), $"{registration.Name} is not three lower-case kebab segments."));
        Assert.Equal(jobs.Count, jobs.Select(registration => registration.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        AssertNone(OutsideTheirOwner(jobs.Select(registration => (registration.Name, registration.JobType)), PrefixOf));
    }

    [Fact]
    public void JobDefinitions_DescribeEachJobInOneSentence()
    {
        var definitions = Registrations().Select(registration => registration.Definition).ToList();

        Assert.NotEmpty(definitions);
        Assert.All(definitions, definition => Assert.Matches(OneSentence, definition.Description));
    }

    // A delivery job is the building block's own class, closed over the subscriber that a module declares.
    internal static Type OwnerOf(Type jobType) =>
        jobType.IsGenericType && jobType.GetGenericTypeDefinition() == typeof(IntegrationEventDeliveryJob<,>) ? jobType.GetGenericArguments()[1] : jobType;

    internal static List<string> OutsideTheirOwner(IEnumerable<(string Name, Type JobType)> jobs, Func<Type, string?> prefixOf) =>
        [.. jobs
            .Where(job => prefixOf(OwnerOf(job.JobType)) is not { } prefix || !job.Name.StartsWith(prefix, StringComparison.Ordinal))
            .Select(job => $"{job.Name} ({job.JobType.FullName})")];

    internal string? PrefixOf(Type owner)
    {
        if (Scope.ModuleOf(owner.Assembly) is { } module)
        {
            return module.Descriptor.PermissionPrefix;
        }

        return Scope.BuildingBlockName(ArchitectureScope.NameOf(owner.Assembly)) is { } concern ? $"platform.{ModuleNames.Kebab(concern)}." : null;
    }

    internal async Task<List<string>> ActivationProblemsAsync(IEnumerable<(string Name, Type JobType)> jobs)
    {
        var problems = new List<string>();
        foreach (var (name, jobType) in jobs)
        {
            await using var scope = Scope.Services.CreateAsyncScope();
            foreach (var type in new[] { jobType, OwnerOf(jobType) }.Distinct())
            {
                try
                {
                    await DisposeAsync(ActivatorUtilities.CreateFactory(type, Type.EmptyTypes)(scope.ServiceProvider, null));
                }
                catch (InvalidOperationException exception)
                {
                    problems.Add($"{name} ({type.FullName}): {exception.Message}");
                }
            }
        }

        return problems;
    }

    private static async Task DisposeAsync(object instance)
    {
        if (instance is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else if (instance is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private List<JobRegistration> Registrations() => [.. Scope.Services.GetServices<JobRegistration>()];
}
