using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>Every editing action reads the query service from the context, and refuses a missing argument.</summary>
[TestClass]
public sealed class FzfQueryEditingActionTests
{
    private static readonly FzfBoundAction KillLine = new("kill-line", null, FzfActionArgumentForm.None);

    [TestMethod]
    public void ExecuteAsync_RefusesNoContext() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfKillLineAction().ExecuteAsync(null!, KillLine, CancellationToken.None));

    [TestMethod]
    public void ExecuteAsync_RefusesNoAction() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfKillLineAction().ExecuteAsync(new FzfActionContext(), null!, CancellationToken.None));

    [TestMethod]
    public void ExecuteAsync_WithoutAQueryService_SaysTheFinderMustProvideOne()
    {
        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(
            () => new FzfKillLineAction().ExecuteAsync(new FzfActionContext(), KillLine, CancellationToken.None));

        Assert.Contains(nameof(IFzfQueryService), error.Message);
    }

    [TestMethod]
    public async Task ExecuteAsync_EditsTheProvidedQuery_AndLetsTheListGoOn()
    {
        FzfActionContext context = new();
        FakeQueryService query = new("abc");
        query.Editor.MoveCursorTo(1);
        context.Provide<IFzfQueryService>(query);

        FzfActionResult result = await new FzfKillLineAction().ExecuteAsync(context, KillLine, CancellationToken.None);

        Assert.AreEqual(FzfActionResult.Continue, result);
        Assert.AreEqual("a", query.Editor.Text);
        Assert.AreEqual("kill-line", new FzfKillLineAction().Name);
    }
}
