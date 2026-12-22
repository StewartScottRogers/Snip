using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Finder.Loop;

/// <summary>A composed screen.</summary>
/// <param name="Frame">The cells.</param>
/// <param name="Cursor">Where the terminal's cursor is shown, or <see langword="null"/> when it is hidden.</param>
/// <param name="QueryScroll">How many runes of a long query are scrolled off to the left, which the next screen starts from.</param>
internal sealed record FzfFinderPicture(ScreenFrame Frame, FrameCursor? Cursor, int QueryScroll);
