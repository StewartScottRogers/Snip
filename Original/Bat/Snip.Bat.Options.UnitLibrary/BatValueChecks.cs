using System.Globalization;

namespace Snip.Bat.Options;

/// <summary>bat's own value parsers for --tabs, --diff-context, --squeeze-limit, --terminal-width and --style.</summary>
internal static class BatValueChecks
{
    private static readonly string[] StyleComponents =
        ["default", "full", "auto", "plain", "changes", "header", "header-filename", "header-filesize", "grid", "rule", "numbers", "snip"];

    /// <summary>Parses an unsigned number the way Rust parses a usize: an optional '+' and decimal digits.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The number.</param>
    /// <returns>True when the text is such a number.</returns>
    public static bool TryParseUnsigned(string text, out ulong value)
    {
        string digits = text.StartsWith('+') ? text[1..] : text;
        value = 0;
        return digits.Length > 0 && digits.All(char.IsAsciiDigit)
            && ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Checks a value of --tabs or --diff-context.</summary>
    /// <param name="text">The value.</param>
    /// <returns>clap's error text, or null.</returns>
    public static string? CheckNumber(string text) => TryParseUnsigned(text, out _) ? null : "must be a number";

    /// <summary>Checks a value of --squeeze-limit.</summary>
    /// <param name="text">The value.</param>
    /// <returns>clap's error text, or null.</returns>
    public static string? CheckSqueezeLimit(string text) => TryParseUnsigned(text, out _) ? null : "Requires a non-negative number";

    /// <summary>Parses a --terminal-width value the way bat does: a 32-bit integer, offset when signed.</summary>
    /// <param name="text">The value.</param>
    /// <param name="width">The width.</param>
    /// <returns>True when the text is a 32-bit integer.</returns>
    public static bool TryParseTerminalWidth(string text, out BatTerminalWidth width)
    {
        bool parsed = int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value) && !text.EndsWith('\0'); // .NET passes over NULs at the end.
        width = new BatTerminalWidth(value, text.StartsWith('+') || text.StartsWith('-'));
        return parsed;
    }

    /// <summary>Checks a value of --terminal-width.</summary>
    /// <param name="text">The value.</param>
    /// <returns>clap's error text, or null.</returns>
    public static string? CheckTerminalWidth(string text)
    {
        if (!TryParseTerminalWidth(text, out BatTerminalWidth width))
        {
            return "must be an offset or number";
        }

        return width.Value == 0 && !width.IsOffset ? "terminal width cannot be zero" : null;
    }

    /// <summary>Checks a value of --style: comma-separated components, each optionally prefixed by one '+' or '-'.</summary>
    /// <param name="text">The value.</param>
    /// <returns>clap's error text naming the first unknown component, or null.</returns>
    public static string? CheckStyle(string text)
    {
        foreach (string component in text.Split(','))
        {
            string name = component.StartsWith('+') || component.StartsWith('-') ? component[1..] : component;
            if (!StyleComponents.Contains(name))
            {
                return $"Unknown style '{name}'";
            }
        }

        return null;
    }
}
