using System.Text;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// The Python <c>str</c> operations <c>print_table</c> uses, counted in code points as CPython counts a
/// <c>str</c> (a surrogate pair is one character): <c>len</c>, <c>s[:stop]</c>, <c>ljust</c> and <c>rjust</c>.
/// </summary>
public static class PythonCodePointText
{
    /// <summary><c>len(text)</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of code points.</returns>
    public static int Length(string text) => CodePoints(text).Count;

    /// <summary><c>text[:stop]</c>, a negative <paramref name="stop"/> counting from the end.</summary>
    /// <param name="text">The text.</param>
    /// <param name="stop">The slice's stop.</param>
    /// <returns>The first code points.</returns>
    public static string Prefix(string text, long stop)
    {
        List<string> codePoints = CodePoints(text);
        return string.Concat(codePoints.Take(PythonSlice.Stop(stop, codePoints.Count)));
    }

    /// <summary><c>text.ljust(width)</c>: padded with spaces on the right to <paramref name="width"/> code points.</summary>
    /// <param name="text">The text.</param>
    /// <param name="width">The width.</param>
    /// <returns>The padded text.</returns>
    public static string LeftJustify(string text, int width) => text + Padding(text, width);

    /// <summary><c>text.rjust(width)</c>: padded with spaces on the left to <paramref name="width"/> code points.</summary>
    /// <param name="text">The text.</param>
    /// <param name="width">The width.</param>
    /// <returns>The padded text.</returns>
    public static string RightJustify(string text, int width) => Padding(text, width) + text;

    private static string Padding(string text, int width) => new(' ', Math.Max(width - Length(text), 0));

    private static List<string> CodePoints(string text)
    {
        List<string> codePoints = new(text.Length);
        int index = 0;
        while (index < text.Length)
        {
            int size = char.IsSurrogatePair(text, index) ? 2 : 1;
            codePoints.Add(text.Substring(index, size));
            index += size;
        }

        return codePoints;
    }
}
