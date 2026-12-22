using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// The group adds every preview action fzf 0.76.0 has. It has no <c>toggle-preview-follow</c> or
/// <c>toggle-preview-cycle</c>: both are <c>unknown action</c>, exit code 2 (measured).
/// </summary>
[TestClass]
public sealed class FzfPreviewActionGroupTests
{
    [TestMethod]
    public void Register_AddsExactlyThePreviewActions()
    {
        FzfActionRegistry registry = new();

        new FzfPreviewActionGroup().Register(registry);

        string[] expected =
        [
            "preview", "change-preview", "change-preview-window", "refresh-preview", "toggle-preview", "show-preview",
            "hide-preview", "toggle-preview-wrap", "toggle-preview-wrap-word", "preview-up", "preview-down",
            "preview-page-up", "preview-page-down", "preview-half-page-up", "preview-half-page-down", "preview-top", "preview-bottom",
        ];
        CollectionAssert.AreEquivalent(expected, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_NoRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewActionGroup().Register(null!));

    [TestMethod]
    public async Task ExecuteAsync_NullArguments_Throw()
    {
        FzfRefreshPreviewAction action = new();
        FzfBoundAction bound = new("refresh-preview", null, FzfActionArgumentForm.None);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await action.ExecuteAsync(null!, bound, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await action.ExecuteAsync(new(), null!, CancellationToken.None));
    }
}
