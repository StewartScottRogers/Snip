namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>make_default_headers</c> (<c>csvkit/cli.py</c> lines 480-484) over agate 1.14.2's
/// <c>letter_name</c> (<c>agate/utils.py</c>): <c>a</c> to <c>z</c>, then <c>aa</c> to <c>zz</c>, then <c>aaa</c>, and so on.
/// </summary>
public static class DefaultHeaders
{
    private const string Letters = "abcdefghijklmnopqrstuvwxyz";

    /// <summary>Makes <paramref name="count"/> default headers, as the Python tuple <c>make_default_headers(n)</c> returns.</summary>
    /// <param name="count">The number of columns.</param>
    /// <returns>The headers.</returns>
    public static ColumnNames Make(int count) =>
        new(Enumerable.Range(0, count).Select(index => (object?)LetterName(index)).ToArray(), isTuple: true);

    /// <summary>agate's <c>letter_name(index)</c>: <c>letters[index % 26] * (index // 26 + 1)</c>.</summary>
    /// <param name="index">The zero-based column index.</param>
    /// <returns>The column's letter name.</returns>
    public static string LetterName(int index) =>
        new(Letters[index % Letters.Length], (index / Letters.Length) + 1);
}
