using System.Text;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Orders a decoded map's keys as Go does when it prints a map (measured): by kind, then by value; and texts by their UTF-8 bytes.</summary>
internal sealed class YamlKeyOrder : IComparer<YamlScalarValue>
{
    /// <summary>Gets the order.</summary>
    public static YamlKeyOrder Instance { get; } = new();

    /// <summary>Compares two texts by their UTF-8 bytes.</summary>
    /// <param name="first">One text.</param>
    /// <param name="second">The other text.</param>
    /// <returns>Below 0, 0 or above 0 as <paramref name="first"/> comes before, is, or comes after <paramref name="second"/>.</returns>
    public static int CompareTexts(string first, string second) =>
        Encoding.UTF8.GetBytes(first).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(second));

    /// <inheritdoc/>
    public int Compare(YamlScalarValue? x, YamlScalarValue? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        int byNumber = (x.Kind, x.Whole, x.Real).CompareTo((y.Kind, y.Whole, y.Real));
        return byNumber != 0 ? byNumber : CompareTexts(x.KeyText, y.KeyText);
    }
}
