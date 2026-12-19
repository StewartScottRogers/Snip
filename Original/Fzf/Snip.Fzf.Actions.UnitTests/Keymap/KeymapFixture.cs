using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>Builds keymaps from fzf command lines, as the finder will.</summary>
internal static class KeymapFixture
{
    public static readonly FzfKeymapSettings Unix = new(IsWindows: false, HasHistory: false, EmitsResizeEvents: false);

    public static FzfBindings Bindings(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return FzfBindings.From(result.Options!);
    }

    public static FzfKeymap Build(params string[] arguments) => FzfKeymap.Build(Bindings(arguments), Unix);

    public static FzfBindingTrigger Key(string name) => FzfBindingTrigger.Key(name);

    public static string Names(FzfKeymap keymap, string key) => Names(keymap.ActionsFor(Key(key)));

    public static string Names(IEnumerable<FzfBoundAction> actions) => string.Join("+", actions.Select(action => action.Argument is null ? action.Name : $"{action.Name}({action.Argument})"));
}
