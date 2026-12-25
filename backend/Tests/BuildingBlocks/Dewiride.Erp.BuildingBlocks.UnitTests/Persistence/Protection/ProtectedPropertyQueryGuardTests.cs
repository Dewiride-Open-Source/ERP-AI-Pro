using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Fields;
using Microsoft.EntityFrameworkCore;
using static Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Protection.PayeeContext;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Protection;

public sealed class ProtectedPropertyQueryGuardTests
{
    private static readonly IFieldProtector Protector = TestProtectors.Create();

    private static readonly string Wanted = "ABCPE1234F";

    private static readonly string[] Several = ["ABCPE1234F", "ABCPE1234G"];

    public static TheoryData<string> Allowed => [.. AllowedQueries.Keys];

    public static TheoryData<string> Refused => [.. RefusedQueries.Keys];

    private static Dictionary<string, Func<PayeeContext, IQueryable>> AllowedQueries { get; } = new(StringComparer.Ordinal)
    {
        ["whole entities"] = context => context.Payees.Where(p => p.Name == Wanted).OrderBy(p => p.Name).Take(5),
        ["whole value"] = context => context.Payees.OrderBy(p => p.Name).Select(p => p.Pan),
        ["value in a new object, paged"] = context => context.Payees.OrderBy(p => p.Name).Select(p => new { p.Name, p.Pan }).Skip(5).Take(5),
        ["value in an initialised object"] = context => context.Payees.Select(p => new Payee { Name = p.Name, Pan = p.Pan }),
        ["value read by name"] = context => context.Payees.Select(p => EF.Property<string?>(p, nameof(Payee.Pan))),
        ["value through a navigation"] = context => context.Payments.Select(p => new { p.Amount, p.Payee.Pan }),
        ["value of a join"] = context => from payment in context.Payments join payee in context.Payees on payment.PayeeId equals payee.Id select new { payment.Amount, payee.Pan },
        ["value of a full join"] = context => context.Payments.FullJoin(context.Payees, x => x.PayeeId, p => p.Id, (x, p) => new { Payment = x == null ? (Guid?)null : x.Id, Pan = p == null ? null : p.Pan }),
        ["value beside a counted group"] = context => context.Payees.GroupJoin(context.Payments, p => p.Id, x => x.PayeeId, (p, payments) => new { p.Name, p.Pan, Payments = payments.Count() }),
        ["value or nothing"] = context => context.Payees.Select(p => p.Name == Wanted ? p.Pan : null),
        ["values in the objects of either branch"] = context => context.Payees.Select(p => p.Name == Wanted ? new { p.Name, Shown = p.Pan } : new { p.Name, Shown = (string?)p.Name }),
        ["values of a nested collection"] = context => context.Payees.Select(p => new { p.Name, Pans = p.Payments.Select(x => x.Payee.Pan).ToList() }),
        ["number of nested values"] = context => context.Payees.Where(p => p.Payments.Select(x => x.Payee.Pan).Count() > 1),
        ["compared with null"] = context => context.Payees.Where(p => p.Pan != null).Select(p => p.Name),
        ["null compared with it"] = context => context.Payees.OrderBy(p => null == p.Pan).Select(p => p.Name),
        ["whether it is there"] = context => context.Payees.Select(p => new { p.Name, HasPan = p.Pan != null }).Where(p => p.HasPan),
        ["another type's property of the same name"] = context => context.Payees.Select(p => new { Pan = p.Name }).Where(p => p.Pan == Wanted),
    };

    private static Dictionary<string, Func<PayeeContext, IQueryable>> RefusedQueries { get; } = new(StringComparer.Ordinal)
    {
        ["filter"] = context => context.Payees.Where(p => p.Pan == Wanted),
        ["filter by a constant"] = context => context.Payees.Where(p => p.Pan == "ABCPE1234F"),
        ["filter by name"] = context => context.Payees.Where(p => EF.Property<string?>(p, nameof(Payee.Pan)) == Wanted),
        ["filter through a navigation"] = context => context.Payments.Where(p => p.Payee.Pan == Wanted),
        ["filter through an interface"] = context => ByInterface(context.Payees),
        ["filter by a list"] = context => context.Payees.Where(p => Several.Contains(p.Pan)),
        ["filter with a text function"] = context => context.Payees.Where(p => p.Pan!.StartsWith("ABC")),
        ["filter with a pattern"] = context => context.Payees.Where(p => EF.Functions.Like(p.Pan, "ABC%")),
        ["filter by its length"] = context => context.Payees.Where(p => p.Pan!.Length == 10),
        ["filter by its emptiness"] = context => context.Payees.Where(p => string.IsNullOrEmpty(p.Pan)),
        ["filter by its characters"] = context => context.Payees.Where(p => p.Pan!.Any()),
        ["filter by a projected value"] = context => context.Payees.Select(p => new { p.Name, p.Pan }).Where(p => p.Pan == Wanted),
        ["filter by a nested value"] = context => context.Payees.Where(p => p.Payments.Select(x => x.Payee.Pan).First() == Wanted),
        ["filter by any nested value"] = context => context.Payees.Where(p => p.Payments.Select(x => x.Payee.Pan).Any(pan => pan == Wanted)),
        ["first nested value that matches"] = context => context.Payees.Select(p => p.Payments.Select(x => x.Payee.Pan).First(pan => pan == Wanted)),
        ["sort"] = context => context.Payees.OrderBy(p => p.Pan),
        ["second sort"] = context => context.Payees.OrderBy(p => p.Name).ThenByDescending(p => p.Pan),
        ["sort of a projected value"] = context => context.Payees.Select(p => p.Pan).OrderBy(pan => pan),
        ["group"] = context => context.Payees.GroupBy(p => p.Pan).Select(g => g.Count()),
        ["distinct"] = context => context.Payees.Select(p => p.Pan).Distinct(),
        ["union"] = context => context.Payees.Select(p => p.Pan).Union(context.Payees.Select(p => p.Name)),
        ["second half of a union"] = context => context.Payees.Select(p => p.Name).Union(context.Payees.Select(p => p.Pan)),
        ["join"] = context => from left in context.Payees join right in context.Payees on left.Pan equals right.Pan select left.Name,
        ["computed value"] = context => context.Payees.Select(p => p.Pan + "!"),
        ["replaced value"] = context => context.Payees.Select(p => p.Pan ?? "none"),
        ["value or another column"] = context => context.Payees.Select(p => p.Name == Wanted ? p.Pan : p.Name),
        ["another column or the value"] = context => context.Payees.Select(p => new { Shown = p.Name == Wanted ? p.Name : p.Pan }),
        ["value or a text"] = context => context.Payees.Select(p => p.Name == Wanted ? p.Pan : "none"),
        ["value or nothing or another column"] = context => context.Payees.Select(p => p.Name == Wanted ? p.Pan : p.Name == "Else" ? null : p.Name),
        ["nested value or another column"] = context => context.Payees.Select(p => p.Name == Wanted ? p.Payments.Select(x => x.Payee.Pan).First() : p.Name),
        ["part of the value"] = context => context.Payees.Select(p => p.Pan!.Substring(0, 2)),
        ["largest value"] = context => context.Payees.Select(p => p.Payments.Max(x => x.Payee.Pan)),
    };

    [Theory]
    [MemberData(nameof(Allowed))]
    public void QueryCompilationStarting_ProtectedValueReadWholeOrComparedWithNull_IsAllowed(string query)
    {
        using var context = new PayeeContext(Protector);

        Assert.Contains("SELECT", AllowedQueries[query](context).ToQueryString(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public void QueryCompilationStarting_ProtectedValueComparedOrComputedWith_IsRefusedNamingTheProperty(string query)
    {
        using var context = new PayeeContext(Protector);

        var exception = Assert.Throws<InvalidOperationException>(() => RefusedQueries[query](context).ToQueryString());

        Assert.StartsWith("Payee.Pan is protected", exception.Message, StringComparison.Ordinal);
    }

    private static IQueryable<T> ByInterface<T>(IQueryable<T> source)
        where T : IIdentified => source.Where(item => item.Pan == Wanted);
}
