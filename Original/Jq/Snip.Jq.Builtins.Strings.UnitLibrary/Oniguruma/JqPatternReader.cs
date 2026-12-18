namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Reads an Oniguruma pattern one character at a time for its translation.
/// </summary>
/// <param name="pattern">The pattern.</param>
internal sealed class JqPatternReader(string pattern)
{
    private int position;

    /// <summary>Gets whether every character has been read.</summary>
    public bool AtEnd => position >= pattern.Length;

    /// <summary>Reads the next character.</summary>
    /// <returns>The character.</returns>
    public char Next() => pattern[position++];

    /// <summary>Gets the character a number of places ahead without reading it, or NUL past the end.</summary>
    /// <param name="ahead">How far ahead: 0 for the next character.</param>
    /// <returns>The character, or NUL.</returns>
    public char Peek(int ahead = 0) => position + ahead < pattern.Length ? pattern[position + ahead] : '\0';

    /// <summary>Reads the next character when it is the one given.</summary>
    /// <param name="expected">The character.</param>
    /// <returns>Whether it was read.</returns>
    public bool TryTake(char expected)
    {
        bool found = Peek() == expected && !AtEnd;
        position += found ? 1 : 0;
        return found;
    }

    /// <summary>Skips characters, at most to the end.</summary>
    /// <param name="count">How many.</param>
    public void Skip(int count) => position = Math.Min(pattern.Length, position + count);

    /// <summary>
    /// Reads the text up to a closing character and the closer itself; when no closer follows, reads nothing.
    /// </summary>
    /// <param name="closer">The closing character.</param>
    /// <param name="text">The text before the closer, or the rest of the pattern when none follows.</param>
    /// <returns>Whether a closer was found.</returns>
    public bool TryTakeUntil(char closer, out string text)
    {
        int end = pattern.IndexOf(closer, position);
        text = end < 0 ? pattern[position..] : pattern[position..end];
        position = end < 0 ? position : end + 1;
        return end >= 0;
    }

    /// <summary>Reads characters while they satisfy a test, at most a number of them.</summary>
    /// <param name="accept">The test.</param>
    /// <param name="most">The most to read.</param>
    /// <returns>The characters read.</returns>
    public string TakeWhile(Func<char, bool> accept, int most = int.MaxValue)
    {
        string taken = PeekWhile(accept, 0, most);
        position += taken.Length;
        return taken;
    }

    /// <summary>Gets, without reading them, the characters from a place ahead that satisfy a test.</summary>
    /// <param name="accept">The test.</param>
    /// <param name="ahead">Where to start: 0 for the next character.</param>
    /// <param name="most">The most to take.</param>
    /// <returns>The characters.</returns>
    public string PeekWhile(Func<char, bool> accept, int ahead, int most = int.MaxValue)
    {
        int start = Math.Min(pattern.Length, position + ahead);
        int end = start;
        while (end < pattern.Length && end - start < most && accept(pattern[end]))
        {
            end++;
        }

        return pattern[start..end];
    }
}
