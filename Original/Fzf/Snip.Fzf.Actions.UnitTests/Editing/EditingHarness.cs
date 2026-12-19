using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// A dispatcher over fzf's default keymap plus the given <c>--bind</c> options, with the editing group's real actions
/// and an <c>execute-silent</c> that logs its argument. <c>change</c> logs <c>change:QUERY</c> and <c>backward-eof</c>
/// logs <c>eof</c>, as the measuring runs did with <c>execute-silent(echo ...)</c>.
/// </summary>
internal sealed class EditingHarness
{
    public EditingHarness(string query = "", int? cursor = null, params string[] arguments)
    {
        Query = new FakeQueryService(query);
        Query.Editor.MoveCursorTo(cursor ?? query.Length);
        FzfActionRegistry registry = new();
        new FzfEditingActionGroup().Register(registry);
        registry.Add(new ScriptedAction("execute-silent", (_, action) =>
        {
            Log.Add(action.Argument == "change" ? $"change:{Query.Editor.Text}" : action.Argument!);
            return FzfActionResult.Continue;
        }));
        Context.Provide<IFzfQueryService>(Query);
        Context.Provide<IFzfDispatchState>(new EditorDispatchState(Query.Editor));
        Dispatcher = new FzfActionDispatcher(
            KeymapFixture.Build(["--bind", "change:execute-silent(change),backward-eof:execute-silent(eof)", .. arguments]),
            registry,
            Context);
    }

    public FakeQueryService Query { get; }

    public FzfActionContext Context { get; } = new();

    public FzfActionDispatcher Dispatcher { get; }

    public List<string> Log { get; } = [];

    public string LogText => string.Join("|", Log);

    /// <summary>The query with a <c>|</c> at the cursor.</summary>
    public string Shown => $"{Query.Editor.TextBeforeCursor}|{Query.Editor.TextAfterCursor}";

    public ValueTask<FzfDispatchOutcome> Press(string key)
    {
        string? typed = FzfKeyTriggers.TypedCharacter(FzfBindingTrigger.Key(key));
        Query.PressedCharacter = typed is null ? new Rune(0) : Rune.GetRuneAt(typed, 0);
        return Dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None);
    }

    public async Task Press(params string[] keys)
    {
        foreach (string key in keys)
        {
            await Press(key);
        }
    }

    public ValueTask<FzfActionResult> Run(string name, string? argument = null) =>
        Dispatcher.RunAsync([new FzfBoundAction(name, argument, argument is null ? FzfActionArgumentForm.None : FzfActionArgumentForm.Delimited)], CancellationToken.None);
}
