namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// A sequence a <see cref="ScreenFrame"/> carries for the terminal itself, such as a Sixel image. The frame writer writes
/// <see cref="Sequence"/> as it is, so only what may reach a terminal unchecked goes in it.
/// </summary>
/// <param name="Row">The row of the cell the cursor is on while the sequence is written, from zero.</param>
/// <param name="Column">The column of that cell, from zero.</param>
/// <param name="Sequence">The bytes to write, as text.</param>
/// <param name="Area">The cells the sequence may draw over: they are all redrawn when the frame's sequences change.</param>
/// <param name="Print">Which drawing of its source this is: a new number has the same sequence written again.</param>
public sealed record ScreenPassThrough(int Row, int Column, string Sequence, ScreenArea Area, long Print);
