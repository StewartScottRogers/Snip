using System.Text;

namespace Snip.Fzf.Render.List;

/// <summary>A line's text cut to fit its columns, ellipses included, with its styled stretches moved to match.</summary>
/// <param name="Runes">The text to draw.</param>
/// <param name="Offsets">The styled stretches, in the drawn text's rune indices.</param>
/// <param name="Width">The columns the drawn text takes.</param>
internal sealed record FzfFittedText(Rune[] Runes, IReadOnlyList<FzfColourOffset> Offsets, int Width);
