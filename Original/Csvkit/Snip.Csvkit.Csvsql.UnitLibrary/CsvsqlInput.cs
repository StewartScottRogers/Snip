using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Csvsql;

/// <summary>One <c>FILE</c> operand as csvsql opened it (<c>self.input_files</c>, csvsql.py lines 142-144).</summary>
/// <param name="Path">The operand as given: <c>-</c> or empty for standard input.</param>
/// <param name="File">What <c>agate.Table.from_csv</c> reads.</param>
public sealed record CsvsqlInput(string Path, AgateCsvInput File);
