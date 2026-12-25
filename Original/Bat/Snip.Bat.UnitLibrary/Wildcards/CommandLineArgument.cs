using System.Text;

namespace Snip.Bat.Wildcards;

/// <summary>One argument of a command line, and the wildcard pattern it is when a wildcard stands outside its quotes.</summary>
internal sealed class CommandLineArgument
{
    private readonly StringBuilder text = new();
    private StringBuilder? pattern;

    /// <summary>Gets the argument without its quotes.</summary>
    public string Text => text.ToString();

    /// <summary>Gets the pattern, in which a quoted wildcard stands for itself, or <see langword="null"/> without a wildcard outside quotes.</summary>
    public string? Pattern => pattern?.ToString();

    /// <summary>Adds a character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="isQuoted">Whether it stood between quotes.</param>
    public void Add(char character, bool isQuoted)
    {
        if (IsWildcard(character) && !isQuoted)
        {
            pattern ??= new StringBuilder(string.Concat(Text.Select(Literally)));
            pattern.Append(character);
        }
        else
        {
            pattern?.Append(Literally(character));
        }

        text.Append(character);
    }

    private static bool IsWildcard(char character) => character is '?' or '*' or '[' or ']';

    private static string Literally(char character) => IsWildcard(character) ? $"[{character}]" : character.ToString();
}
