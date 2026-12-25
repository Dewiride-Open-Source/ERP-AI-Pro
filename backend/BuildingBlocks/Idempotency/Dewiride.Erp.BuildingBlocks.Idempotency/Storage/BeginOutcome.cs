namespace Dewiride.Erp.BuildingBlocks.Idempotency.Storage;

internal sealed record BeginOutcome(BeginState State, StoredResponse? Response = null)
{
    public static readonly BeginOutcome Started = new(BeginState.Started);
}
