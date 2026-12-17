namespace Snip.Miller.Options;

/// <summary>Splits text into lines as Go's <c>bufio.Reader.ReadString('\n')</c> loop in Miller does.</summary>
internal static class MillerLines
{
    /// <summary>
    /// Gives each line that ends in a newline, without it; a last line with no newline is
    /// dropped, as upstream's loop stops at end of file before using it (measured with
    /// <c>.mlrrc</c>). A carriage return before the newline is kept.
    /// </summary>
    public static IEnumerable<string> CompleteLines(string text)
    {
        string[] pieces = text.Split('\n');
        return pieces.Take(pieces.Length - 1);
    }
}
