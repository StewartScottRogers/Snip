namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep's refusal of a pattern that names a line feed when it searches line by line: a raw line feed,
/// or the escape <c>\n</c> outside a character class.
/// </summary>
internal static class LiteralNewline
{
    /// <summary>ripgrep's whole error text for such a pattern.</summary>
    public const string ErrorText = "rg: the literal \"\\n\" is not allowed in a regex\n\nConsider enabling multiline mode with the --multiline flag (or -U for short).\nWhen multiline mode is enabled, new line characters can be matched.\n";

    /// <summary>Whether <paramref name="pattern"/>, in the regex crate's syntax, names a line feed.</summary>
    public static bool Appears(string pattern)
    {
        int classDepth = 0;
        int index = 0;
        while (index < pattern.Length)
        {
            if (NamesLineFeed(pattern, index, classDepth))
            {
                return true;
            }

            classDepth += ClassDepthChange(pattern[index], classDepth);
            index += pattern[index] == '\\' ? 2 : 1;
        }

        return false;
    }

    private static bool NamesLineFeed(string pattern, int index, int classDepth) =>
        pattern[index] == '\n' || (pattern[index] == '\\' && classDepth == 0 && index + 1 < pattern.Length && pattern[index + 1] == 'n');

    private static int ClassDepthChange(char current, int classDepth) => current switch
    {
        '[' => 1,
        ']' when classDepth > 0 => -1,
        _ => 0,
    };
}
