using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>A mouse event in the light of those before it, as <see cref="FzfClickTracker"/> gives it.</summary>
/// <param name="Row">The row, from zero at the top of the finder.</param>
/// <param name="Column">The column, from zero.</param>
/// <param name="IsDown">Whether a button is held: a press or a drag (fzf's <c>me.Down</c>).</param>
/// <param name="IsPress">Whether the button went down with this event (fzf's <c>click</c>).</param>
/// <param name="IsClick">Whether the button came up where it went down (fzf's <c>clicked</c>).</param>
/// <param name="IsDoubleClick">Whether this ends a double click (fzf's <c>me.Double</c>), which it does as the button comes up.</param>
internal readonly record struct FzfPointer(int Row, int Column, bool IsDown, bool IsPress, bool IsClick, bool IsDoubleClick)
{
    /// <summary>Whether the pointer is in the rectangle.</summary>
    public bool IsIn(FzfRectangle rectangle) => IsInRows(rectangle) && IsInColumns(rectangle);

    /// <summary>Whether the pointer is in one of the rectangle's rows, in any column.</summary>
    public bool IsInRows(FzfRectangle rectangle) => Row >= rectangle.Top && Row < rectangle.Top + rectangle.Height;

    /// <summary>Whether the pointer is in one of the rectangle's columns, in any row.</summary>
    public bool IsInColumns(FzfRectangle rectangle) => Column >= rectangle.Left && Column < rectangle.Left + rectangle.Width;
}
