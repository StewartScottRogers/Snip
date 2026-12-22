using System.Collections.Frozen;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's checks of <c>--bind</c> expressions: its <c>parseKeymap</c>, <c>maskActionContents</c> and <c>parseActionList</c>.</summary>
internal static class FzfBindingChecks
{
    private static readonly Regex ArgumentActionPattern = new(@"[:+](become|execute(?:-multi|-silent)?|reload(?:-sync)?|preview|(?:change|bg-transform|transform)-(?:query|prompt|(?:border|list|preview|input|header|footer)-label|header-lines|header|footer|search|with-nth|nth|pointer|ghost|info-command)|bg-transform|transform|change-(?:preview-window|preview|multi)|(?:re|un|toggle-)bind|pos|put|print|search|trigger)", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex ActionNamePattern = new("^[a-zA-Z-]+", RegexOptions.CultureInvariant);

    private static readonly FrozenSet<string> PlainActions = new[]
    {
        "ignore", "beginning-of-line", "abort", "accept", "accept-non-empty", "accept-or-print-query", "print-query",
        "refresh-preview", "replace-query", "backward-char", "backward-delete-char", "backward-delete-char/eof",
        "backward-word", "backward-subword", "clear-screen", "delete-char", "delete-char/eof", "deselect", "end-of-line",
        "cancel", "clear-query", "clear-multi", "clear-selection", "forward-char", "forward-word", "forward-subword",
        "jump", "jump-accept", "kill-line", "kill-word", "kill-subword", "unix-line-discard", "line-discard",
        "unix-word-rubout", "word-rubout", "yank", "backward-kill-word", "backward-kill-subword", "toggle-down",
        "toggle-up", "toggle-in", "toggle-out", "toggle-all", "toggle-search", "toggle-track", "toggle-track-current",
        "toggle-input", "hide-input", "show-input", "toggle-header", "toggle-wrap", "toggle-wrap-word", "toggle-zoom",
        "toggle-multi-line", "toggle-hscroll", "toggle-raw", "enable-raw", "disable-raw", "show-header", "hide-header",
        "track", "track-current", "untrack-current", "select", "select-all", "deselect-all", "close", "toggle", "down",
        "down-match", "up", "up-match", "first", "top", "last", "best", "page-up", "page-down", "half-page-up",
        "half-page-down", "prev-history", "previous-history", "next-history", "up-selected", "prev-selected",
        "down-selected", "next-selected", "show-preview", "hide-preview", "toggle-preview", "toggle-preview-wrap",
        "toggle-preview-wrap-word", "toggle-sort", "offset-up", "offset-down", "offset-middle", "preview-top",
        "preview-bottom", "preview-up", "preview-down", "preview-page-up", "preview-page-down", "preview-half-page-up",
        "preview-half-page-down", "enable-search", "disable-search", "wait", "bell", "exclude", "exclude-multi",
        "bg-cancel", "change-multi",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly string[] TargetSuffixes =
    [
        "list-label", "border-label", "preview-label", "input-label", "header-label", "footer-label", "info-command",
        "footer", "header", "header-lines", "ghost", "nth", "with-nth", "pointer", "prompt", "query", "search",
    ];

    private static readonly FrozenSet<string> ArgumentActions = new[]
    {
        "become", "reload", "reload-sync", "unbind", "rebind", "toggle-bind", "preview", "change-header",
        "change-header-lines", "change-footer", "change-list-label", "change-border-label", "change-preview-label",
        "change-input-label", "change-header-label", "change-footer-label", "change-info-command", "change-ghost",
        "change-pointer", "change-preview-window", "change-preview", "change-prompt", "change-query", "change-multi",
        "change-nth", "change-with-nth", "pos", "execute", "execute-silent", "execute-multi", "print", "put", "transform",
        "bg-transform", "trigger", "search",
    }.Concat(TargetSuffixes.SelectMany(suffix => new[] { $"transform-{suffix}", $"bg-transform-{suffix}" }))
        .ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenDictionary<char, char> ClosingDelimiters = "([{<".Zip(")]}>")
        .Concat("~!@#$%^&*;/|".Select(c => (First: c, Second: c)))
        .ToFrozenDictionary(pair => pair.First, pair => pair.Second);

    private static readonly FrozenSet<string> KeyTargetActions = new[] { "unbind", "rebind", "toggle-bind" }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Checks a <c>--bind</c> expression as fzf's <c>parseKeymap</c> does and gives it back unchanged.</summary>
    public static string CheckBinding(string value)
    {
        ParseBinding(value);
        return value;
    }

    /// <summary>
    /// Parses a <c>--bind</c> expression as fzf's <c>parseKeymap</c> does, giving each key name it binds with its
    /// action list, in order; a key named before a later key's <c>:</c> (<c>alt-j,alt-k:down</c>) gets that list too.
    /// </summary>
    public static IReadOnlyList<FzfBindingEntry> ParseBinding(string value)
    {
        string masked = MaskActionContents(value);
        int index = 0;
        List<string> pendingKeys = [];
        List<FzfBindingEntry> entries = [];
        foreach (string maskedPair in masked.Split(','))
        {
            string originalPair = value.Substring(index, maskedPair.Length);
            index += maskedPair.Length + 1;
            string[] pair = maskedPair.Split(':', 2);
            if (pair[0].Length == 0)
            {
                throw new FzfOptionsException("key name required");
            }

            pendingKeys.Add(pair[0]);
            if (pair.Length == 2)
            {
                string originalActions = originalPair[(pair[0].Length + 1)..];
                entries.AddRange(pendingKeys.Select(keyName => ParseActionList(keyName, IsPrintableKeyName(keyName), pair[1], originalActions)).ToList());
                pendingKeys.Clear();
            }
        }

        return pendingKeys.Count == 0 ? entries : throw new FzfOptionsException($"bind action not specified: {string.Join(", ", pendingKeys)}");
    }

    /// <summary>Parses an action list that belongs to no key, as fzf's <c>parseSingleActionList</c> does.</summary>
    public static IReadOnlyList<FzfBoundAction> ParseSingleActionList(string value, bool putAllowed) =>
        ParseActionList(string.Empty, putAllowed, MaskActionContents(":" + value)[1..], value).Actions;

    /// <summary>Whether a masked key name is a printable character: an escaped <c>:</c>, <c>,</c> or <c>+</c>, or a key fzf reads as one.</summary>
    private static bool IsPrintableKeyName(string keyName) =>
        keyName is [FzfKeyNames.EscapedColon or FzfKeyNames.EscapedComma or FzfKeyNames.EscapedPlus]
        || FzfKeyNames.IsPrintableCharacter(FzfKeyNames.ParseKeyChords(keyName, "key name required")[0]);

    /// <summary>Masks the arguments of actions that take one, so separators inside them are not read as separators.</summary>
    private static string MaskActionContents(string action)
    {
        StringBuilder masked = new();
        while (action.Length > 0)
        {
            Match name = ArgumentActionPattern.Match(action);
            if (!name.Success)
            {
                masked.Append(action);
                break;
            }

            int end = name.Index + name.Length;
            masked.Append(action, 0, end);
            action = MaskArgument(masked, action[end..]);
        }

        return EscapeKeySeparators(masked.ToString());
    }

    /// <summary>Masks one action's argument at the start of <paramref name="rest"/> and gives back what follows it.</summary>
    private static string MaskArgument(StringBuilder masked, string rest)
    {
        if (rest.StartsWith(':'))
        {
            masked.Append(' ', rest.Length);
            return string.Empty;
        }

        return rest.Length > 0 && ClosingDelimiters.TryGetValue(rest[0], out char closing) ? MaskDelimitedArgument(masked, rest, closing) : rest;
    }

    /// <summary>Masks an argument between <paramref name="rest"/>'s first character and <paramref name="closing"/>, which ends the text or comes before a <c>+</c> or <c>,</c>.</summary>
    private static string MaskDelimitedArgument(StringBuilder masked, string rest, char closing)
    {
        string end = Regex.Escape(closing.ToString());
        Match argument = Regex.Match(rest, $@"^{Regex.Escape(rest[0].ToString())}.*?({end}[+,]|{end}\z)", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        if (!argument.Success)
        {
            masked.Append(rest);
            return string.Empty;
        }

        int length = argument.Length - (rest[argument.Length - 1] is '+' or ',' ? 1 : 0);
        masked.Append(' ', length);
        return rest[length..];
    }

    private static string EscapeKeySeparators(string masked) => masked
        .Replace(",,,", $",{FzfKeyNames.EscapedComma},", StringComparison.Ordinal)
        .Replace(",:,", $",{FzfKeyNames.EscapedColon},", StringComparison.Ordinal)
        .Replace("::", $"{FzfKeyNames.EscapedColon}:", StringComparison.Ordinal)
        .Replace(",:", $"{FzfKeyNames.EscapedComma}:", StringComparison.Ordinal)
        .Replace("+:", $"{FzfKeyNames.EscapedPlus}:", StringComparison.Ordinal);

    /// <summary>
    /// Parses each action of a <c>+</c>-separated list given to <paramref name="keyName"/>. fzf joins an action
    /// whose <c>:</c> argument runs past a <c>+</c> to the next one, but masking leaves no <c>+</c> after such an
    /// argument, so each part is one action. An empty first part keeps the key's earlier actions.
    /// </summary>
    private static FzfBindingEntry ParseActionList(string keyName, bool putAllowed, string masked, string original)
    {
        string[] maskedSpecs = masked.Split('+');
        bool keepsEarlierActions = maskedSpecs[0].Length == 0;
        List<FzfBoundAction> actions = [];
        int index = maskedSpecs[0].Length + 1;
        if (!keepsEarlierActions)
        {
            actions.Add(ParseAction(original[..maskedSpecs[0].Length], putAllowed));
        }

        foreach (string maskedSpec in maskedSpecs.Skip(1))
        {
            actions.Add(ParseAction(original.Substring(index, maskedSpec.Length), putAllowed));
            index += maskedSpec.Length + 1;
        }

        return new FzfBindingEntry(keyName, keepsEarlierActions, actions);
    }

    private static FzfBoundAction ParseAction(string spec, bool putAllowed)
    {
        string lower = spec.ToLowerInvariant();
        if (PlainActions.Contains(lower))
        {
            return new FzfBoundAction(lower, null, FzfActionArgumentForm.None);
        }

        if (lower == "put")
        {
            CheckPut(putAllowed);
            return new FzfBoundAction(lower, null, FzfActionArgumentForm.None);
        }

        string name = ArgumentActionName(lower) ?? throw new FzfOptionsException($"unknown action: {spec}");
        int offset = name.Length;
        bool colon = spec[offset] == ':';
        string argument = colon ? spec[(offset + 1)..] : spec[(offset + 1)..^1];
        CheckActionArgument(name, spec[..offset], argument);
        return new FzfBoundAction(name, argument, colon ? FzfActionArgumentForm.Colon : FzfActionArgumentForm.Delimited);
    }

    private static void CheckPut(bool putAllowed)
    {
        if (!putAllowed)
        {
            throw new FzfOptionsException("unable to put non-printable character");
        }
    }

    /// <summary>The name of an action that takes an argument, as fzf's <c>isExecuteAction</c> finds it, or <see langword="null"/>.</summary>
    private static string? ArgumentActionName(string lower)
    {
        if (MaskActionContents(":" + lower)[1..] == lower)
        {
            return null;
        }

        string name = ActionNamePattern.Match(lower).Value;
        return ArgumentActions.Contains(name) ? name : null;
    }

    private static void CheckActionArgument(string name, string originalName, string argument)
    {
        if (KeyTargetActions.Contains(name))
        {
            FzfKeyNames.ParseKeyChords(argument, originalName + " target required");
        }
        else if (name == "change-preview-window")
        {
            foreach (string layout in argument.Split('|'))
            {
                FzfPreviewWindowChecks.CheckPreviewWindow(layout);
            }
        }
    }
}
