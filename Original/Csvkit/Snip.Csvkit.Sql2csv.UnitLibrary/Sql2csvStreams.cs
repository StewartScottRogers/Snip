namespace Snip.Csvkit.Sql2csv;

/// <summary>sql2csv's standard streams.</summary>
/// <param name="Input">Standard input.</param>
/// <param name="Output">Standard output.</param>
/// <param name="Error">Standard error.</param>
internal sealed record Sql2csvStreams(TextReader Input, TextWriter Output, TextWriter Error);
