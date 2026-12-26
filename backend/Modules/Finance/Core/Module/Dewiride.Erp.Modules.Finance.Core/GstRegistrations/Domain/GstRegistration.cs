using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

// The registration of the one company the ERP serves, so every row has the same id and the table holds one at most. Its State is
// the one the first two digits of the GSTIN name (CGST Rules, rule 10(1)).
internal sealed class GstRegistration : AggregateRoot<GstRegistrationId>, IAuditable, IVersioned
{
    public static readonly GstRegistrationId CompanyId = GstRegistrationId.From(new Guid("0197a2f0-6c00-7000-8000-000000000001"));

    private GstRegistration(GstRegistrationId id)
        : base(id)
    {
    }

    public string Gstin { get; private set; } = string.Empty;

    public string StateCode => Gstins.StateCodeOf(Gstin);

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Result<GstRegistration> Enter(string? gstin)
    {
        var registration = new GstRegistration(CompanyId);
        var numbered = registration.Renumber(gstin);

        return numbered.IsFailure ? numbered.Error! : registration;
    }

    public Result Renumber(string? gstin)
    {
        if (string.IsNullOrWhiteSpace(gstin))
        {
            return GstRegistrationErrors.GstinRequired;
        }

        if (!Gstins.TryNormalise(gstin, out var number))
        {
            return GstRegistrationErrors.GstinInvalid;
        }

        Gstin = number;

        return Result.Success();
    }
}
