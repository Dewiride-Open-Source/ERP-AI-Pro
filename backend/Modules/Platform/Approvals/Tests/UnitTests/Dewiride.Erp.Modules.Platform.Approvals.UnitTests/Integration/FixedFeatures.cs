using Microsoft.FeatureManagement;
using Microsoft.FeatureManagement.FeatureFilters;

namespace Dewiride.Erp.Modules.Platform.Approvals.UnitTests.Integration;

// The module's own flag is on or off as the test says, and no other flag may be asked for.
internal sealed class FixedFeatures(bool isOn) : IVariantFeatureManagerSnapshot
{
    public IAsyncEnumerable<string> GetFeatureNamesAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public ValueTask<bool> IsEnabledAsync(string feature, CancellationToken cancellationToken = default)
    {
        Assert.Equal(ApprovalsModule.FeatureFlag, feature);

        return ValueTask.FromResult(isOn);
    }

    public ValueTask<bool> IsEnabledAsync<TContext>(string feature, TContext context, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public ValueTask<Variant> GetVariantAsync(string feature, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public ValueTask<Variant> GetVariantAsync(string feature, ITargetingContext context, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
