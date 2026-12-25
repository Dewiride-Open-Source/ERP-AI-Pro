using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// The converters of a model hold the protector of the context the model was built for, so contexts with different protectors,
// such as the hosts of two test classes, never share a model.
internal sealed class ProtectedModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime)
    {
        ArgumentNullException.ThrowIfNull(context);

        return (context.GetType(), (context as ModuleDbContext)?.Protector, designTime);
    }
}
