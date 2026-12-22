using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>The group registers every <c>change-*</c>, <c>transform*</c> and <c>bg-transform*</c> action of fzf 0.76.0 that no other group owns.</summary>
[TestClass]
public sealed class FzfTransformActionGroupTests
{
    private static readonly string[] ChangeableNames =
    [
        "prompt", "ghost", "info-command", "border-label", "list-label", "input-label", "header-label", "footer-label",
        "preview-label", "header", "footer", "header-lines", "pointer", "nth", "with-nth",
    ];

    private static readonly string[] ActionNames =
    [
        .. ChangeableNames.Select(name => $"change-{name}"),
        .. ChangeableNames.Append("query").Append("search").SelectMany(name => new[] { $"transform-{name}", $"bg-transform-{name}" }),
        "transform", "bg-transform", "bg-cancel", "change-multi", "trigger",
    ];

    [TestMethod]
    public void Register_AddsEveryActionOfTheGroup()
    {
        FzfActionRegistry registry = new();

        new FzfTransformActionGroup().Register(registry);

        CollectionAssert.AreEquivalent(ActionNames, registry.Names.ToArray());
    }

    [TestMethod]
    public void BuiltIn_FindsTheGroup_ThroughItsAssemblyAttribute() =>
        CollectionAssert.IsSubsetOf(ActionNames, FzfActionRegistry.BuiltIn().Names.ToArray());

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfTransformActionGroup().Register(null!));
}
