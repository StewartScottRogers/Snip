namespace Snip.Eza.Render.Grid;

/// <summary>
/// One cell of eza's one-line or grid layout: the text to print and the number of terminal
/// columns it takes, which leaves out colour escapes and counts an icon as the renderer does.
/// </summary>
/// <param name="Text">The bytes to print for the cell, escapes and icons included.</param>
/// <param name="DisplayWidth">The terminal columns the cell takes on screen.</param>
public readonly record struct GridCell(string Text, int DisplayWidth);
