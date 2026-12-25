namespace Dewiride.Erp.ArchitectureRules;

// A set of rules over one scope. A test project runs it in a sealed class of its own that derives from it and takes the project's
// scope as its class fixture.
public abstract class ScopedRules(ArchitectureScope scope)
{
    protected ArchitectureScope Scope { get; } = scope;

    // Every breach by its whole name, which xUnit's own message of a collection that is not empty cuts short.
    protected static void AssertNone(IEnumerable<string?> breaches)
    {
        var found = breaches.ToList();
        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }
}
