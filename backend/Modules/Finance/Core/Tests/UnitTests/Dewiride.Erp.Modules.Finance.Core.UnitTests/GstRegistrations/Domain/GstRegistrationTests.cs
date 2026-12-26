using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

namespace Dewiride.Erp.Modules.Finance.Core.UnitTests.GstRegistrations.Domain;

public sealed class GstRegistrationTests
{
    [Theory]
    [InlineData("27AAAAA0000A1Z5")]
    [InlineData(" 27 aaaaa0000a 1z5 ")]
    [InlineData("27-AAAAA0000A-1Z5")]
    public void Enter_GstinInAnyGroupingAndCase_KeepsItTidyWithTheStateOfItsFirstTwoDigits(string typed)
    {
        var result = GstRegistration.Enter(typed);

        Assert.True(result.IsSuccess);
        Assert.Equal("27AAAAA0000A1Z5", result.Value.Gstin);
        Assert.Equal("27", result.Value.StateCode);
    }

    [Fact]
    public void Enter_Twice_GivesBothTheSameId()
    {
        var first = GstRegistration.Enter("27AAAAA0000A1Z5");
        var second = GstRegistration.Enter("08AAAAA0000A1Z5");

        Assert.Equal(GstRegistration.CompanyId, first.Value.Id);
        Assert.Equal(first.Value.Id, second.Value.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Enter_WithoutAGstin_FailsWithGstinRequired(string? typed)
    {
        AssertRefused("gst-registration.gstin-required", GstRegistration.Enter(typed).Error);
    }

    [Theory]
    [InlineData("27AAAAA0000A1Z")]
    [InlineData("27AAAAA0000A1Z55")]
    [InlineData("AAAAAA0000A1Z55")]
    [InlineData("27AAAAA0000A1Z*")]
    public void Enter_MalformedGstin_FailsWithGstinInvalid(string typed)
    {
        AssertRefused("gst-registration.gstin-invalid", GstRegistration.Enter(typed).Error);
    }

    [Fact]
    public void Renumber_MalformedGstin_KeepsTheGstinAsItWas()
    {
        var registration = GstRegistration.Enter("27AAAAA0000A1Z5").Value;

        var result = registration.Renumber("27");

        AssertRefused("gst-registration.gstin-invalid", result.Error);
        Assert.Equal("27AAAAA0000A1Z5", registration.Gstin);
    }

    private static void AssertRefused(string code, Error? error)
    {
        Assert.NotNull(error);
        Assert.Equal(code, error.Code);
        Assert.Equal(nameof(GstRegistration.Gstin), Assert.Single(error.Fields.Keys));
    }
}
