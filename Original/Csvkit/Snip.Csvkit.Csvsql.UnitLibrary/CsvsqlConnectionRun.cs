using Snip.Csvkit.Agatesql.Naming;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvsql;

/// <summary>What an <see cref="IConnectionRunner"/> reads and writes: csvsql's state when <c>main</c> reaches line 147 with a connection string.</summary>
/// <param name="Options">The options; <see cref="CsvsqlOptions.ConnectionString"/> is set.</param>
/// <param name="Inputs">The opened inputs, in order.</param>
/// <param name="TableNames">The table name of each input, taken in order.</param>
/// <param name="TableReader">Reads an input into a table.</param>
/// <param name="LineNumbers">Whether <c>-l</c> asks the CSV writer for line numbers (<c>self.writer_kwargs</c>).</param>
/// <param name="StandardOutput">Standard output.</param>
/// <param name="StandardError">Standard error.</param>
/// <param name="Environment">The tool's surroundings (the file system <c>--query</c> file names and database files are read from).</param>
public sealed record CsvsqlConnectionRun(
    CsvsqlOptions Options,
    IReadOnlyList<CsvsqlInput> Inputs,
    CsvsqlTableNames TableNames,
    CsvsqlTableReader TableReader,
    bool LineNumbers,
    TextWriter StandardOutput,
    TextWriter StandardError,
    CsvkitToolEnvironment Environment);
