namespace Snip.Csvkit.Csvsql;

/// <summary>csvsql's standard streams.</summary>
/// <param name="Input">Standard input.</param>
/// <param name="Output">Standard output.</param>
/// <param name="Error">Standard error.</param>
internal sealed record CsvsqlStreams(TextReader Input, TextWriter Output, TextWriter Error);
