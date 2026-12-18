namespace Snip.Csvkit.Csvsql.Execution;

/// <summary>
/// Answers csvsql's connection branch (<c>--db</c>, <c>--query</c>, <c>--insert</c>) until BL-332 ports it: a message on
/// standard error and exit 2, as <c>NotYetPorted.Report</c> answers a command not yet ported.
/// </summary>
public sealed class NotYetPortedConnectionRunner : IConnectionRunner
{
    /// <summary>The message written to standard error.</summary>
    public const string Message = "snip csv csvsql: --db, --query and --insert are not yet ported from csvkit.\n";

    /// <summary>The exit code: Snip's usage error, as for a command not yet ported.</summary>
    public const int ExitCode = 2;

    /// <inheritdoc/>
    public int Run(CsvsqlConnectionRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        run.StandardError.Write(Message);
        return ExitCode;
    }
}
