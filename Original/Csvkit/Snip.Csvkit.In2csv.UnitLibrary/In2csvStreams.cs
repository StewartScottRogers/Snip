using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv;

/// <summary>What one in2csv run reads from and writes to besides its arguments.</summary>
/// <param name="Input">Standard input.</param>
/// <param name="Output">Standard output.</param>
/// <param name="Error">Standard error.</param>
/// <param name="Environment">The tool's surroundings.</param>
/// <param name="TimeProvider">The clock type inference reads, or <see langword="null"/> for the system clock.</param>
/// <param name="CreateFile">Creates (or truncates) a file for writing, for <c>--write-sheets</c>.</param>
internal sealed record In2csvStreams(TextReader Input, TextWriter Output, TextWriter Error, CsvkitToolEnvironment Environment, TimeProvider? TimeProvider, Func<string, Stream> CreateFile);
