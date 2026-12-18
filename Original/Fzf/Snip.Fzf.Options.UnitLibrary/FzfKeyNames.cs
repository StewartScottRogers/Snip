using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's key and event names for <c>--expect</c>, <c>--bind</c> and the bind actions that name keys.</summary>
internal static class FzfKeyNames
{
    private static readonly Regex AltCommaPattern = new("(alt-),", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The character fzf puts in place of a comma that is a key, not a separator.</summary>
    public const char EscapedComma = '\u0001';

    /// <summary>The character fzf puts in place of a colon that is a key, not a separator.</summary>
    public const char EscapedColon = '\u0000';

    /// <summary>The character fzf puts in place of a plus that is a key, not a separator.</summary>
    public const char EscapedPlus = '\u0002';

    private static readonly FrozenSet<string> Named = new[]
    {
        "up", "down", "left", "right", "enter", "return", "space", "backspace", "bspace", "bs", "ctrl-space", "ctrl-^",
        "ctrl-6", "ctrl-/", "ctrl-_", "ctrl-\\", "ctrl-]", "change", "backward-eof", "start", "load", "focus", "result",
        "result-final", "resize", "one", "zero", "jump", "jump-cancel", "click-header", "click-footer", "multi",
        "alt-enter", "alt-return", "alt-space", "alt-bs", "alt-bspace", "alt-backspace", "ctrl-bs", "ctrl-bspace",
        "ctrl-backspace", "ctrl-alt-bs", "ctrl-alt-bspace", "ctrl-alt-backspace", "alt-up", "alt-down", "alt-left",
        "alt-right", "alt-home", "alt-end", "alt-delete", "alt-page-up", "alt-page-down", "tab", "btab", "shift-tab",
        "esc", "delete", "del", "home", "end", "insert", "pgup", "page-up", "pgdn", "page-down", "left-click",
        "right-click", "shift-left-click", "shift-right-click", "double-click", "scroll-up", "scroll-down",
        "shift-scroll-up", "shift-scroll-down", "preview-scroll-up", "preview-scroll-down", "f10", "f11", "f12",
        "ctrl-alt-shift-up", "ctrl-alt-shift-down", "ctrl-alt-shift-right", "ctrl-alt-shift-left", "ctrl-alt-shift-home",
        "ctrl-alt-shift-end", "ctrl-alt-shift-delete", "ctrl-alt-shift-page-up", "ctrl-alt-shift-page-down",
    }.Concat(ModifiedMovementKeys()).ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Checks comma-separated key names as fzf's <c>parseKeyChords</c> does and gives them back, with <paramref name="emptyMessage"/> when there are none.</summary>
    public static IReadOnlyList<string> ParseKeyChords(string value, string emptyMessage)
    {
        if (value.Length == 0)
        {
            throw new FzfOptionsException(emptyMessage);
        }

        string escaped = AltCommaPattern.Replace(value, "$1" + EscapedComma);
        IEnumerable<string> tokens = escaped.Split(',').Concat(NamesTheCommaKey(escaped) ? [","] : []);
        List<string> keys = [.. tokens.Where(token => token.Length > 0).Select(token => token.Replace(EscapedComma, ','))];
        keys.ForEach(CheckKey);
        return keys;
    }

    /// <summary>Whether comma-separated key names name the comma key itself, which fzf reads from a lone comma or a run of them.</summary>
    private static bool NamesTheCommaKey(string escaped) =>
        escaped == "," || escaped.StartsWith(",,", StringComparison.Ordinal) || escaped.EndsWith(",,", StringComparison.Ordinal) || escaped.Contains(",,,", StringComparison.Ordinal);

    /// <summary>Whether a key fzf has checked is a printable character, which the <c>put</c> action may type.</summary>
    public static bool IsPrintableCharacter(string key)
    {
        if (key.Equals("space", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        Rune[] runes = [.. key.EnumerateRunes()];
        return runes.Length == 1 && IsGraphic(runes[0]);
    }

    private static void CheckKey(string key)
    {
        string lower = key.ToLowerInvariant();
        if (Named.Contains(lower) || IsPatternKey(key, lower))
        {
            return;
        }

        if (lower.StartsWith("every(", StringComparison.Ordinal) && lower.EndsWith(')'))
        {
            CheckEveryInterval(key[6..^1]);
            return;
        }

        throw new FzfOptionsException($"unsupported key: {key}");
    }

    private static bool IsPatternKey(string key, string lower)
    {
        int runes = key.EnumerateRunes().Count();
        return IsControlLetter(lower, "ctrl-alt-") || IsControlLetter(lower, "ctrl-") || IsAltCharacter(lower, runes) || IsFunctionKey(key, lower) || runes == 1;
    }

    private static bool IsAltCharacter(string lower, int runes) => runes == 5 && lower.StartsWith("alt-", StringComparison.Ordinal);

    private static bool IsFunctionKey(string key, string lower) => key.Length == 2 && lower[0] == 'f' && key[1] is >= '1' and <= '9';

    private static bool IsControlLetter(string lower, string prefix) =>
        lower.Length == prefix.Length + 1 && lower.StartsWith(prefix, StringComparison.Ordinal) && char.IsAsciiLetterLower(lower[^1]);

    private static void CheckEveryInterval(string seconds)
    {
        bool parsed = double.TryParse(seconds.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value);
        if (!parsed || !double.IsFinite(value) || value <= 0)
        {
            throw new FzfOptionsException("every() requires a positive number of seconds");
        }

        if (Math.Round(Math.Max(value, 0.01) * 1000, MidpointRounding.AwayFromZero) > int.MaxValue)
        {
            throw new FzfOptionsException("every() interval is too large");
        }
    }

    private static bool IsGraphic(Rune rune) => Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format
        or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
        or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

    private static IEnumerable<string> ModifiedMovementKeys()
    {
        string[] movements = ["up", "down", "left", "right", "home", "end", "delete", "page-up", "page-down"];
        string[] twoModifierPairs = ["alt-shift", "shift-alt", "ctrl-alt", "alt-ctrl", "ctrl-shift", "shift-ctrl"];
        return movements.SelectMany(movement => twoModifierPairs.Select(pair => $"{pair}-{movement}")
            .Append($"ctrl-{movement}").Append($"shift-{movement}"));
    }
}
