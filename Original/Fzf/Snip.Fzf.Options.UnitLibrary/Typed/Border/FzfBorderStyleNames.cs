using System.Collections.Frozen;

namespace Snip.Fzf.Options.Typed.Border;

/// <summary>fzf 0.76.0's <c>parseBorder</c>: a border style by its name.</summary>
internal static class FzfBorderStyleNames
{
    private static readonly FrozenDictionary<string, FzfBorderStyle> Styles = new Dictionary<string, FzfBorderStyle>
    {
        ["line"] = FzfBorderStyle.Line,
        ["inline"] = FzfBorderStyle.Inline,
        ["rounded"] = FzfBorderStyle.Rounded,
        ["sharp"] = FzfBorderStyle.Sharp,
        ["bold"] = FzfBorderStyle.Bold,
        ["block"] = FzfBorderStyle.Block,
        ["thinblock"] = FzfBorderStyle.ThinBlock,
        ["double"] = FzfBorderStyle.Double,
        ["dashed"] = FzfBorderStyle.Dashed,
        ["horizontal"] = FzfBorderStyle.Horizontal,
        ["vertical"] = FzfBorderStyle.Vertical,
        ["top"] = FzfBorderStyle.Top,
        ["bottom"] = FzfBorderStyle.Bottom,
        ["left"] = FzfBorderStyle.Left,
        ["right"] = FzfBorderStyle.Right,
        ["none"] = FzfBorderStyle.None,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The style <paramref name="name"/> names, case sensitive, or fzf's error.</summary>
    public static FzfBorderStyle Parse(string name) =>
        Styles.TryGetValue(name, out FzfBorderStyle style)
            ? style
            : throw new FzfOptionsException("invalid border style (expected: rounded|sharp|bold|block|thinblock|double|dashed|horizontal|vertical|top|bottom|left|right|line|inline|none)");
}
