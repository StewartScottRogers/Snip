namespace Snip.Eza.Render.Long;

/// <summary>The entries of one long view and how its header is printed.</summary>
/// <param name="Columns">The columns, from <see cref="LongColumnSelection.Select"/>.</param>
/// <param name="Rows">The entries, each with one cell per column.</param>
/// <param name="Header">Whether <c>-h</c>/<c>--header</c> prints a header line.</param>
/// <param name="UnderlineHeader">Whether colour is on, so each header is underlined (<c>ESC[4m</c>).</param>
/// <param name="Windows">Whether the permissions column holds Windows attributes, headed <c>Mode</c>.</param>
public sealed record LongListing(IReadOnlyList<LongColumn> Columns, IReadOnlyList<LongRow> Rows, bool Header, bool UnderlineHeader, bool Windows);
