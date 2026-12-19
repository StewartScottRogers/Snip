using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// One placeholder found in a command template, translated from the <c>placeholder</c> pattern and
/// <c>parsePlaceholder</c> in fzf 0.76.0's <c>src/terminal.go</c> (MIT).
/// </summary>
/// <param name="Escaped">Whether a backslash came before it, so it stands for itself.</param>
/// <param name="Body">The placeholder with its flags removed (<c>{+sf1}</c> becomes <c>{1}</c>), or without its backslash when escaped.</param>
/// <param name="Flags">Its flags.</param>
internal sealed record FzfPlaceholder(bool Escaped, string Body, FzfPlaceholderFlags Flags)
{
    /// <summary>fzf's placeholder pattern; anything it does not match is left in the template as written.</summary>
    internal static readonly Regex Pattern = new(
        @"\\?(?:\{[+*sfr]*[0-9,-.]*\}|\{q(?::s?[0-9,-.]+)?\}|\{fzf:(?:query|action|prompt)\}|\{[+*]?f?nf?\})",
        RegexOptions.CultureInvariant);

    /// <summary>The flag characters, in the order of <see cref="FlagValues"/>; <c>q</c> stays in the body.</summary>
    private const string FlagCharacters = "*+snfrq";

    private static readonly FzfPlaceholderFlags[] FlagValues =
    [
        FzfPlaceholderFlags.Asterisk,
        FzfPlaceholderFlags.Plus,
        FzfPlaceholderFlags.PreserveSpace,
        FzfPlaceholderFlags.Number,
        FzfPlaceholderFlags.File,
        FzfPlaceholderFlags.Raw,
        FzfPlaceholderFlags.ForceUpdate,
    ];

    /// <summary>Reads one text the pattern matched.</summary>
    /// <param name="match">The matched text.</param>
    /// <returns>The placeholder.</returns>
    internal static FzfPlaceholder Parse(string match)
    {
        if (match[0] == '\\')
        {
            return new FzfPlaceholder(true, match[1..], FzfPlaceholderFlags.None);
        }

        return match.StartsWith("{fzf:", StringComparison.Ordinal)
            ? new FzfPlaceholder(false, match, FzfPlaceholderFlags.ForceUpdate)
            : WithoutFlags(match);
    }

    private static FzfPlaceholder WithoutFlags(string match)
    {
        FzfPlaceholderFlags flags = FzfPlaceholderFlags.None;
        StringBuilder body = new("{");
        foreach (char character in match[1..])
        {
            FzfPlaceholderFlags flag = FlagOf(character);
            flags |= flag;
            if (flag is FzfPlaceholderFlags.None or FzfPlaceholderFlags.ForceUpdate)
            {
                body.Append(character);
            }
        }

        return new FzfPlaceholder(false, body.ToString(), flags);
    }

    private static FzfPlaceholderFlags FlagOf(char character)
    {
        int index = FlagCharacters.IndexOf(character, StringComparison.Ordinal);
        return index < 0 ? FzfPlaceholderFlags.None : FlagValues[index];
    }
}
