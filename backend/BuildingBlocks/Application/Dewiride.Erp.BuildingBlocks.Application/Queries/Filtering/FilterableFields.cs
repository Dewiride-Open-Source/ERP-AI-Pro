using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;

public sealed class FilterableFields<T>
{
    private readonly Dictionary<string, FilterableField> _fields = new(FieldName.Comparer);

    public IReadOnlyCollection<string> Names => _fields.Keys;

    public FilterableFields<T> Add<TValue>(string name, Expression<Func<T, TValue>> selector, params IReadOnlyList<FilterOperator> operators)
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(operators);

        return Add(new FilterableField(name, selector, typeof(TValue), operators.Count > 0 ? operators : DefaultOperators(typeof(TValue))));
    }

    public FilterableFields<T> AddSearch(string name, Func<string, Expression<Func<T, bool>>> matches)
    {
        ArgumentNullException.ThrowIfNull(matches);

        return Add(new FilterableField(name, null, typeof(string), [FilterOperator.Contains]) { Search = matches });
    }

    internal bool TryGet(string name, [NotNullWhen(true)] out FilterableField? field) => _fields.TryGetValue(name, out field);

    private FilterableFields<T> Add(FilterableField field)
    {
        if (!FieldName.IsValid(field.Name))
        {
            throw new ArgumentException($"'{field.Name}' is not a field name; use letters and digits starting with a letter.", nameof(field));
        }

        _fields.Add(field.Name, field);

        return this;
    }

    private static IReadOnlyList<FilterOperator> DefaultOperators(Type valueType)
    {
        var type = Nullable.GetUnderlyingType(valueType) ?? valueType;
        if (type == typeof(string))
        {
            return FilterOperators.Text;
        }

        if (type == typeof(bool))
        {
            return FilterOperators.Flag;
        }

        if (type.IsEnum || type == typeof(Guid) || type == typeof(Currency) || IsStronglyTypedId(type))
        {
            return FilterOperators.Equality;
        }

        return FilterOperators.Comparable;
    }

    private static bool IsStronglyTypedId(Type type) =>
        type.IsValueType && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IStronglyTypedId<>));
}
