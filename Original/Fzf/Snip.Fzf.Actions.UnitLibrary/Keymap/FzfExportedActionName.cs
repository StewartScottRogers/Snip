using System.Collections.Frozen;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// The name fzf 0.76.0 exports for an action as <c>FZF_ACTION</c> and <c>{fzf:action}</c>: its <c>actionType.Name</c>
/// (<c>src/terminal.go</c>, MIT), the Go constant's name in kebab case, which some <c>--bind</c> names differ from.
/// </summary>
internal static class FzfExportedActionName
{
    /// <summary>What fzf exports before any action has run (<c>actStart</c>).</summary>
    public const string BeforeAnyAction = "start";

    /// <summary>What fzf exports after an unbound character key typed its character (<c>actChar</c>).</summary>
    public const string TypedCharacter = "char";

    private static readonly FrozenDictionary<string, string> Renamed = new Dictionary<string, string>
    {
        ["backward-delete-char/eof"] = "backward-delete-char-eof",
        ["backward-kill-subword"] = "backward-kill-sub-word",
        ["backward-subword"] = "backward-sub-word",
        ["clear-multi"] = "clear-selection",
        ["delete-char/eof"] = "delete-char-eof",
        ["down-selected"] = "next-selected",
        ["forward-subword"] = "forward-sub-word",
        ["kill-subword"] = "kill-sub-word",
        ["line-discard"] = "unix-line-discard",
        ["pos"] = "position",
        ["previous-history"] = "prev-history",
        ["toggle-down"] = "down",
        ["toggle-up"] = "up",
        ["top"] = "first",
        ["track"] = "track-current",
        ["up-selected"] = "prev-selected",
        ["word-rubout"] = "unix-word-rubout",
        [FzfInternalActionNames.MultiToggleDown] = "toggle-down",
        [FzfInternalActionNames.MultiToggleUp] = "toggle-up",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // fzf's processExecution: a command never sees the action that ran it, but the one before.
    private static readonly FrozenSet<string> RunsCommand = new[]
    {
        "become", "change-info-command", "change-preview", "execute", "execute-multi", "execute-silent", "preview",
        "refresh-preview", "reload", "reload-sync",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The name exported once an action has run.</summary>
    /// <param name="name">The action's <c>--bind</c> name.</param>
    /// <returns>The name, or <see langword="null"/> for an action that runs a command, which leaves the name exported before.</returns>
    public static string? Of(string name)
    {
        bool isTransform = name.StartsWith("transform", StringComparison.Ordinal) || name.StartsWith("bg-transform", StringComparison.Ordinal);
        return isTransform || RunsCommand.Contains(name) ? null : Renamed.GetValueOrDefault(name, name);
    }
}
