using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>A part of a line as it is drawn: fitted to its columns, and the column its tab stops count from.</summary>
/// <param name="Text">The fitted text.</param>
/// <param name="TabColumn">The columns drawn before it that its tabs count.</param>
internal readonly record struct FzfLinePart(FzfFittedText Text, int TabColumn);
