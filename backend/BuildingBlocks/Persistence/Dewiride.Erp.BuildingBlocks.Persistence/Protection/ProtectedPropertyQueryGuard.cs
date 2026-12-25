using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// The database holds a different ciphertext every time a value is protected, so a comparison there would find nothing instead
// of failing; the query is refused before it is compiled.
public sealed class ProtectedPropertyQueryGuard : IQueryExpressionInterceptor
{
    public Expression QueryCompilationStarting(Expression queryExpression, QueryExpressionEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is { } context && ProtectedProperties.Of(context.Model) is { IsEmpty: false } properties)
        {
            new ProtectedPropertyQueryVisitor(properties).Check(queryExpression);
        }

        return queryExpression;
    }
}
