namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>A row of the screen: a part of a line of the file.</summary>
/// <param name="Line">The line, counted from the first one held.</param>
/// <param name="Start">Where in the line it starts.</param>
/// <param name="Length">Its length.</param>
internal readonly record struct ViewedRow(int Line, int Start, int Length);
