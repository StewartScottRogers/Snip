using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit;

/// <summary>Runs one csvkit tool with the arguments after its name, and returns its exit code.</summary>
/// <param name="arguments">The arguments after the tool's name.</param>
/// <param name="standardInput">Standard input.</param>
/// <param name="standardOutput">Standard output.</param>
/// <param name="standardError">Standard error.</param>
/// <param name="environment">The environment variables, terminals and file system the tool reads.</param>
/// <param name="databaseFiles">The file system of the database files csvsql and sql2csv open; no other tool opens one.</param>
/// <returns>The tool's own exit code.</returns>
internal delegate int CsvkitToolRun(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, ISqliteFileStore databaseFiles);
