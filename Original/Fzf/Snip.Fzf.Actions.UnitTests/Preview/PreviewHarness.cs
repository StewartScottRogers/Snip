using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// The preview window of an fzf command line over a scripted screen of 12 text lines, its first frame drawn, with the
/// cursor on the line <c>a 1</c> of <c>a 1</c>, <c>b 2</c>, <c>c 3</c>. Keys run through the built-in registry.
/// </summary>
internal sealed class PreviewHarness
{
    private readonly FzfActionContext context = new();
    private readonly FzfActionDispatcher dispatcher;

    public PreviewHarness(params string[] arguments)
    {
        FzfOptionsParseResult parsed = FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(parsed.ErrorMessage);
        FzfOptions options = parsed.Options!;
        FzfKeymap keymap = KeymapFixture.Build(arguments);
        string command = arguments.Where(argument => argument.StartsWith("--preview=", StringComparison.Ordinal)).Select(argument => argument["--preview=".Length..]).LastOrDefault(string.Empty);
        FzfPreviewWindowSettings settings = new(
            command,
            FzfPreviewWindowSpec.From(options, FzfBorderStyles.UnixDefault),
            FzfPreviewWindowSpec.DefaultBorderFrom(options, FzfBorderStyles.UnixDefault));
        Finder.List("a 1", "b 2", "c 3");
        FzfPlaceholderSettings placeholders = new(FzfShell.Choose(FzfPlatform.Unix, "/bin/sh", string.Empty), FzfPlaceholderDelimiter.Awk, false, "\n");
        Preview = new FzfPreviewWindow(settings, Screen, Screen, new FzfPlaceholderExpander(placeholders, Finder), Finder);
        context.Provide(Preview);
        context.Provide<IFzfDispatchState>(Finder);
        dispatcher = new FzfActionDispatcher(keymap, FzfActionRegistry.BuiltIn(), context);
        Preview.LayOutAgain();
        FirstCalls = Screen.TakeCalls();
    }

    public FakeCommandFinder Finder { get; } = new();

    public FakePreviewScreen Screen { get; } = new();

    public FzfPreviewWindow Preview { get; }

    /// <summary>Gets what the first frame asked for.</summary>
    public string FirstCalls { get; }

    /// <summary>A preview showing <paramref name="lines"/> lines of text.</summary>
    public static PreviewHarness Showing(int lines, params string[] arguments)
    {
        PreviewHarness harness = new(["--preview=seq", .. arguments]);
        harness.Preview.Text.LineCount = lines;
        return harness;
    }

    /// <summary>Runs one action written as in <c>--bind</c> and gives what it asked for.</summary>
    public async Task<string> RunAsync(string action)
    {
        FzfBoundAction bound = KeymapFixture.Bindings("--bind", "x:" + action).Bindings[0].Actions[0];
        Assert.AreEqual(FzfActionResult.Continue, await dispatcher.RunAsync([bound], CancellationToken.None));
        return Screen.TakeCalls();
    }

    /// <summary>Presses keys bound with <c>--bind</c> and gives what the last one asked for.</summary>
    public async Task<string> PressAsync(params string[] keys)
    {
        foreach (string key in keys)
        {
            Screen.TakeCalls();
            await dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None);
        }

        return Screen.TakeCalls();
    }
}
