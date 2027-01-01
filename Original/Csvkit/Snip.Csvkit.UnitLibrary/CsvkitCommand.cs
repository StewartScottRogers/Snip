using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit;

/// <summary>
/// <c>snip csv</c>: filter, convert and summarise CSV data. Ported from csvkit 2.2.0 (https://github.com/wireservice/csvkit).
/// The first operand names the csvkit tool (<c>snip csv csvcut -c 1 data.csv</c> runs <c>csvcut -c 1 data.csv</c>);
/// the rest are that tool's own arguments, and the tool's own output and exit code are returned (ADR-0067).
/// On Windows the tool's arguments are first expanded as csvkit expands them there: <c>~</c>, environment variables and wildcards (ADR-0175).
/// </summary>
public sealed class CsvkitCommand : ISnipCommand
{
    private readonly Func<SnipInvocation, CsvkitToolEnvironment> environmentFor;
    private readonly IArgumentFileSystem argumentFileSystem;
    private readonly bool isWindows;
    private readonly ISqliteFileStore databaseFiles;

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the process's environment, console and disk.</summary>
    public CsvkitCommand()
        : this(new DiskSqliteFileStore())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the given surroundings.</summary>
    /// <param name="environmentFor">Returns the environment variables, terminals and file system a run's tool reads.</param>
    /// <param name="argumentFileSystem">The file system wildcard arguments are matched against on Windows.</param>
    /// <param name="isWindows">Whether the platform is Windows, where csvkit expands its own arguments.</param>
    /// <param name="databaseFiles">The file system of the database files csvsql and sql2csv open.</param>
    internal CsvkitCommand(Func<SnipInvocation, CsvkitToolEnvironment> environmentFor, IArgumentFileSystem argumentFileSystem, bool isWindows, ISqliteFileStore databaseFiles)
    {
        this.environmentFor = environmentFor;
        this.argumentFileSystem = argumentFileSystem;
        this.isWindows = isWindows;
        this.databaseFiles = databaseFiles;
    }

    private CsvkitCommand(ISqliteFileStore databaseFiles)
        : this(CsvkitProcessEnvironment.For, new DiskArgumentFileSystem(), OperatingSystem.IsWindows(), databaseFiles)
    {
    }

    /// <summary>
    /// Returns a command whose csvsql and sql2csv read sqlite database files but never create or change one, for a host
    /// whose caller is not the user, such as the MCP server (ADR-0183). Databases in memory are not limited.
    /// </summary>
    /// <returns>The command; its summary states the limit.</returns>
    public static CsvkitCommand WithReadOnlyDatabaseFiles() =>
        new(new ReadOnlySqliteFileStore(new DiskSqliteFileStore()))
        {
            Summary = "Filter, convert and summarise CSV data, and query it or a sqlite database file with SQL; csvsql and sql2csv never create or change a database file here",
        };

    /// <inheritdoc/>
    public string Name => "csv";

    /// <inheritdoc/>
    public string Summary { get; private init; } = "Filter, convert and summarise CSV data";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("csvkit", new Uri("https://github.com/wireservice/csvkit"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => CsvkitAiHelp.Text;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if (invocation.Arguments.Count == 0)
        {
            return CsvkitToolUsage.ReportMissingTool(invocation.Error);
        }

        string toolName = invocation.Arguments[0];
        if (!CsvkitTools.ByName.TryGetValue(toolName, out CsvkitToolRun? run))
        {
            return CsvkitToolUsage.ReportUnknownTool(invocation.Error, toolName);
        }

        CsvkitToolEnvironment environment = environmentFor(invocation);
        if (PythonStartupEncoding.Refusal(environment.ReadEnvironmentVariable) is { } refusal)
        {
            invocation.Error.Write(refusal);
            return 1;
        }

        WindowsArgumentExpander expander = new(environment.ReadEnvironmentVariable, argumentFileSystem);
        IReadOnlyList<string> toolArguments = expander.Expand([.. invocation.Arguments.Skip(1)], isWindows);
        // A cancelled run stops at its next read of standard input or of a file (ADR-0587, ADR-0589).
        using CancellableCalls calls = new(invocation.Cancellation);
        return run(toolArguments, calls.Watch(invocation.Input), invocation.Output, invocation.Error, ReadingUnder(calls, environment), databaseFiles);
    }

    private static CsvkitToolEnvironment ReadingUnder(CancellableCalls calls, CsvkitToolEnvironment environment)
    {
        Func<string, Stream> openFile = environment.OpenFile;
        return environment with { OpenFile = path => calls.Own(calls.Call(() => openFile(path))) };
    }
}
