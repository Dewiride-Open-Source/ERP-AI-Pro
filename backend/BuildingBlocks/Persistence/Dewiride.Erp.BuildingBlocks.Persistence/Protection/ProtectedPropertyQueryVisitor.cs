using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// Allows a protected property in two places only: read whole in the result of a query, and compared with null. A sequence whose
// elements hold one may afterwards be paged, counted and materialised; every other operator would work on the ciphertext.
internal sealed class ProtectedPropertyQueryVisitor(ProtectedProperties properties) : ExpressionVisitor
{
    private static readonly FrozenSet<string> Projecting = FrozenSet.ToFrozenSet(
        [
            nameof(Queryable.Select), nameof(Queryable.SelectMany), nameof(Queryable.Join), nameof(Queryable.LeftJoin), nameof(Queryable.RightJoin), nameof(Queryable.FullJoin),
            nameof(Queryable.GroupJoin),
        ],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> Counting = FrozenSet.ToFrozenSet([nameof(Queryable.Any), nameof(Queryable.Count), nameof(Queryable.LongCount)], StringComparer.Ordinal);

    private static readonly FrozenSet<string> Passing = FrozenSet.ToFrozenSet(
        [
            nameof(Queryable.Skip), nameof(Queryable.Take), nameof(Queryable.First), nameof(Queryable.FirstOrDefault), nameof(Queryable.Single), nameof(Queryable.SingleOrDefault),
            nameof(Queryable.Last), nameof(Queryable.LastOrDefault), nameof(Queryable.ElementAt), nameof(Queryable.ElementAtOrDefault), nameof(Queryable.AsQueryable),
            nameof(Enumerable.AsEnumerable), nameof(Enumerable.ToList), nameof(Enumerable.ToArray),
            nameof(EntityFrameworkQueryableExtensions.TagWith), nameof(EntityFrameworkQueryableExtensions.TagWithCallSite),
            nameof(EntityFrameworkQueryableExtensions.AsNoTracking), nameof(EntityFrameworkQueryableExtensions.AsNoTrackingWithIdentityResolution),
            nameof(RelationalQueryableExtensions.AsSingleQuery), nameof(RelationalQueryableExtensions.AsSplitQuery),
        ],
        StringComparer.Ordinal);

    private IReadOnlyProperty? _read;

    public void Check(Expression query) => ReadWhole(query);

    protected override Expression VisitMember(MemberExpression node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (TryFind(node, out var property, out _))
        {
            throw Refused(property);
        }

        return base.VisitMember(node);
    }

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (TryFind(node, out var property, out _))
        {
            throw Refused(property);
        }

        return ReadThrough(node) ? throw Refused(_read!) : node;
    }

    protected override Expression VisitBinary(BinaryExpression node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node.NodeType is ExpressionType.Equal or ExpressionType.NotEqual)
        {
            var compared = IsNull(node.Right) ? node.Left : IsNull(node.Left) ? node.Right : null;
            if (compared is not null && TryFind(WithoutConversion(compared), out _, out var instance))
            {
                Visit(instance);
                return node;
            }
        }

        return base.VisitBinary(node);
    }

    // Visits an expression whose value becomes part of the result as it is, and tells whether it holds a protected value.
    private bool ReadWhole(Expression expression)
    {
        var value = WithoutConversion(expression);
        if (TryFind(value, out var property, out var instance))
        {
            Visit(instance);
            _read = property;
            return true;
        }

        switch (value)
        {
            case MethodCallExpression call:
                return ReadThrough(call);
            case NewExpression created:
                return ReadEach(created.Arguments);
            case NewArrayExpression array when array.NodeType == ExpressionType.NewArrayInit:
                return ReadEach(array.Expressions);
            case MemberInitExpression { Bindings: var bindings } initialised when bindings.All(binding => binding is MemberAssignment):
                return ReadEach([.. initialised.NewExpression.Arguments, .. bindings.Cast<MemberAssignment>().Select(binding => binding.Expression)]);
            case ConditionalExpression conditional:
                Visit(conditional.Test);
                return ReadEither(conditional.IfTrue, conditional.IfFalse);
            default:
                Visit(value);
                return false;
        }
    }

    private bool ReadEach(IEnumerable<Expression> expressions) => expressions.Aggregate(false, (holds, expression) => ReadWhole(expression) | holds);

    // SQL gives both branches of a condition one type, so a protected value stands beside nothing but null, while branches that
    // create objects are read member by member.
    private bool ReadEither(Expression ifTrue, Expression ifFalse)
    {
        if (IsNull(ifTrue) || IsNull(ifFalse) || !(IsText(ifTrue) || IsText(ifFalse)))
        {
            return ReadEach([ifTrue, ifFalse]);
        }

        Visit(ifTrue);
        Visit(ifFalse);
        return false;
    }

    private bool ReadThrough(MethodCallExpression call)
    {
        if (!IsQueryOperator(call))
        {
            base.VisitMethodCall(call);
            return false;
        }

        var source = call.Arguments[0];
        var holds = ReadWhole(source);
        var name = call.Method.Name;
        if (holds && (IsText(source) || !(Passing.Contains(name) || Counting.Contains(name)) || call.Arguments.Skip(1).Any(argument => WithoutConversion(argument) is LambdaExpression)))
        {
            throw Refused(_read!);
        }

        var projects = Projecting.Contains(name);
        var parameters = call.Method.GetParameters();
        for (var index = 1; index < call.Arguments.Count; index++)
        {
            if (projects && parameters[index].Name is "selector" or "resultSelector" && WithoutConversion(call.Arguments[index]) is LambdaExpression projection)
            {
                holds = ReadWhole(projection.Body);
            }
            else
            {
                Visit(call.Arguments[index]);
            }
        }

        return holds && !Counting.Contains(name);
    }

    private bool TryFind(Expression expression, [NotNullWhen(true)] out IReadOnlyProperty? property, out Expression? instance)
    {
        (property, instance) = expression switch
        {
            MemberExpression { Expression: { } owner } member => (properties.Find(WithoutConversion(owner).Type, member.Member.Name), owner),
            MethodCallExpression { Method.Name: nameof(EF.Property) } call when call.Method.DeclaringType == typeof(EF) && call.Arguments[1] is ConstantExpression { Value: string name } =>
                (properties.Find(WithoutConversion(call.Arguments[0]).Type, name), call.Arguments[0]),
            _ => (null, null),
        };

        return property is not null;
    }

    private static bool IsQueryOperator(MethodCallExpression call) =>
        call.Object is null && call.Arguments.Count > 0
        && (call.Method.DeclaringType == typeof(Queryable) || call.Method.DeclaringType == typeof(Enumerable)
            || call.Method.DeclaringType == typeof(EntityFrameworkQueryableExtensions) || call.Method.DeclaringType == typeof(RelationalQueryableExtensions));

    private static bool IsText(Expression expression) => WithoutConversion(expression).Type == typeof(string);

    private static bool IsNull(Expression expression) => WithoutConversion(expression) is ConstantExpression { Value: null } or DefaultExpression { Type.IsValueType: false };

    private static Expression WithoutConversion(Expression expression)
    {
        while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.TypeAs or ExpressionType.Quote } conversion)
        {
            expression = conversion.Operand;
        }

        return expression;
    }

    private static InvalidOperationException Refused(IReadOnlyProperty property) =>
        new($"{ProtectedPropertyConventions.NameOf(property)} is protected, so the database holds only its ciphertext and cannot filter, sort, group, join or compute with it. " +
            "Read it whole in the last projection of the query or compare it with null, and work with its value in memory.");
}
