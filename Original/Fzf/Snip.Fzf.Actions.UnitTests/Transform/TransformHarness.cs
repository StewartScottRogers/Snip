using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// A dispatcher over the given <c>--bind</c> options with the transform and editing groups' real actions, a scripted
/// process runner, and an <c>accept</c> that stops the list. Commands run through <c>sh -c</c>.
/// </summary>
internal sealed class TransformHarness
{
    public TransformHarness(params string[] arguments)
    {
        Query = new FakeQueryService(string.Empty);
        Finder = new FakeSettingsFinder(Query);
        Background = new FzfBackgroundTransforms(Runner);
        FzfActionRegistry registry = new();
        new FzfTransformActionGroup().Register(registry);
        new FzfEditingActionGroup().Register(registry);
        registry.Add(new ScriptedAction("accept", (_, _) => FzfActionResult.Stop));
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, null, string.Empty);
        Context.Provide(Background);
        Context.Provide(Selection);
        Context.Provide(shell);
        Context.Provide(new FzfPlaceholderExpander(new FzfPlaceholderSettings(shell, FzfPlaceholderDelimiter.Awk, false, "\n"), Finder));
        Context.Provide<IFzfProcessRunner>(Runner);
        Context.Provide<IFzfQueryService>(Query);
        Context.Provide<IFzfSettingsService>(Finder);
        Context.Provide<IFzfChildEnvironmentSource>(Finder);
        Context.Provide<IFzfPlaceholderState>(Finder);
        Context.Provide<IFzfSearchSwitches>(Finder);
        Context.Provide<IFzfDispatchState>(Finder);
        Dispatcher = new FzfActionDispatcher(KeymapFixture.Build(arguments), registry, Context);
    }

    public FakeQueryService Query { get; }

    public FakeSettingsFinder Finder { get; }

    public ScriptedProcessRunner Runner { get; } = new();

    public FzfBackgroundTransforms Background { get; }

    public FzfSelection Selection { get; } = new(new FzfSelectionSettings { Multi = int.MaxValue });

    public FzfActionContext Context { get; } = new();

    public FzfActionDispatcher Dispatcher { get; }

    /// <summary>The shell commands run so far.</summary>
    public string[] Commands => [.. Runner.Requests.Select(request => request.CommandLine.Arguments[^1])];

    /// <summary>Makes the next command print <paramref name="output"/> and exit with <paramref name="exitCode"/>.</summary>
    public TransformHarness Printing(string output, int exitCode = 0)
    {
        Runner.Respond(FzfProcessResult.Exited(exitCode, output));
        return this;
    }

    public ValueTask<FzfDispatchOutcome> Press(string key)
    {
        string? typed = FzfKeyTriggers.TypedCharacter(FzfBindingTrigger.Key(key));
        Query.PressedCharacter = typed is null ? new Rune(0) : Rune.GetRuneAt(typed, 0);
        return Dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None);
    }

    public ValueTask<FzfActionResult> Run(string name, string? argument) =>
        Dispatcher.RunAsync([new FzfBoundAction(name, argument, argument is null ? FzfActionArgumentForm.None : FzfActionArgumentForm.Delimited)], CancellationToken.None);

    /// <summary>Starts the queued background commands and applies the first to end.</summary>
    public async Task<FzfActionResult> ApplyNextFinished()
    {
        Background.StartQueued();
        return await Background.ApplyAsync(await Background.Finished.ReadAsync(), CancellationToken.None);
    }
}
