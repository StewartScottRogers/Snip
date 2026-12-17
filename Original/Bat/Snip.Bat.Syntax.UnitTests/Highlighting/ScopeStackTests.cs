namespace Snip.Bat.Syntax.Highlighting;

[TestClass]
public sealed class ScopeStackTests
{
    [TestMethod]
    public void Apply_PopAndClearPastTheBottom_StopAtAnEmptyStackAndRestoreBringsBackWhatWasCleared()
    {
        ScopeStack stack = new();
        stack.Apply(new PushScopeOperation("a"));
        stack.Apply(new PushScopeOperation("b"));
        stack.Apply(new ClearScopesOperation(5));
        CollectionAssert.AreEqual(Array.Empty<string>(), stack.Scopes.ToArray());
        stack.Apply(new PushScopeOperation("c"));
        stack.Apply(RestoreScopesOperation.Instance);
        CollectionAssert.AreEqual(new[] { "c", "a", "b" }, stack.Scopes.ToArray());
        stack.Apply(new PopScopesOperation(9));
        CollectionAssert.AreEqual(Array.Empty<string>(), stack.Scopes.ToArray());
    }

    [TestMethod]
    public void Apply_RestoreWithNothingCleared_LeavesTheStack()
    {
        ScopeStack stack = new();
        stack.Apply(new PushScopeOperation("a"));
        stack.Apply(RestoreScopesOperation.Instance);
        CollectionAssert.AreEqual(new[] { "a" }, stack.Scopes.ToArray());
    }

    [TestMethod]
    public void Apply_ClearAll_TakesEveryScope()
    {
        ScopeStack stack = new();
        stack.Apply(new PushScopeOperation("a"));
        stack.Apply(new ClearScopesOperation(null));
        CollectionAssert.AreEqual(Array.Empty<string>(), stack.Scopes.ToArray());
    }
}
