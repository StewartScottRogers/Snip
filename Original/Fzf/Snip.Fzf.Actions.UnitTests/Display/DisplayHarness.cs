using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Display;

/// <summary>Runs display actions by name through the built-in registry, over a <see cref="FakeDisplay"/>.</summary>
internal sealed class DisplayHarness
{
    private readonly FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

    public DisplayHarness()
    {
        Context.Provide<IFzfDisplaySettings>(Display);
        Context.Provide<IFzfScreen>(Display);
        Context.Provide<IFzfPrintQueue>(Display);
        Context.Provide<IFzfRawSwitch>(Display);
    }

    public FakeDisplay Display { get; } = new();

    public FzfActionContext Context { get; } = new();

    /// <summary>Runs one action, which must let the action list go on.</summary>
    public async Task RunAsync(string name, string? argument = null)
    {
        Assert.IsTrue(registry.TryGet(name, out IFzfAction? action), name);
        FzfBoundAction bound = new(name, argument, argument is null ? FzfActionArgumentForm.None : FzfActionArgumentForm.Delimited);
        Assert.AreEqual(FzfActionResult.Continue, await action.ExecuteAsync(Context, bound, CancellationToken.None));
    }
}
