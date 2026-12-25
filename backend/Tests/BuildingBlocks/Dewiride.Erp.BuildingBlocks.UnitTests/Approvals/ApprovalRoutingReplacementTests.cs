using Dewiride.Erp.BuildingBlocks.Approvals;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals;

public sealed class ApprovalRoutingReplacementTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReplaceApprovalRouting_BeforeOrAfterTheBuildingBlock_IsTheOneRoutingAndMayAskTheDeclaredOne(bool before)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        if (before)
        {
            builder.Services.ReplaceApprovalRouting<FirstRouting>();
            builder.AddErpApprovals();
        }
        else
        {
            builder.AddErpApprovals();
            builder.Services.ReplaceApprovalRouting<FirstRouting>();
        }

        Assert.Equal(typeof(FirstRouting), Assert.Single(builder.Services, descriptor => descriptor.ServiceType == typeof(IApprovalRouting)).ImplementationType);
        Assert.Single(builder.Services, descriptor => descriptor.ServiceType == typeof(DeclaredStepsRouting));
    }

    [Fact]
    public void ReplaceApprovalRouting_ASecondTime_ThrowsNamingBoth()
    {
        var services = new ServiceCollection().ReplaceApprovalRouting<FirstRouting>();

        var thrown = Assert.Throws<InvalidOperationException>(() => services.ReplaceApprovalRouting<SecondRouting>());

        Assert.Contains(nameof(FirstRouting), thrown.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(SecondRouting), thrown.Message, StringComparison.Ordinal);
    }

    private class FirstRouting : IApprovalRouting
    {
        public Task<IReadOnlyList<ApprovalStepPlan>> PlanAsync(ApprovalToRoute approval, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class SecondRouting : FirstRouting;
}
