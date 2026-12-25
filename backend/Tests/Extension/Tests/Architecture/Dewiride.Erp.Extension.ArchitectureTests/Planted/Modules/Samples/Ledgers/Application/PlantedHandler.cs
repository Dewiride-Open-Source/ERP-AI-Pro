namespace Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Application;

public sealed class PlantedHandler(IHttpContextAccessor accessor)
{
    public IHttpContextAccessor Accessor { get; } = accessor;
}
