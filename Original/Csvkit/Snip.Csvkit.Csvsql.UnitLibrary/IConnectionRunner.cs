namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvsql's run with a connection (<c>--db</c>, or <c>--query</c> on in-memory SQLite): <c>create_engine</c> and the
/// connection (csvsql.py lines 146-169) and <c>_failsafe_main</c>'s connection branch (lines 176-267): tables created
/// and rows inserted, <c>--before-insert</c>, <c>--after-insert</c> and <c>--query</c> run, the last result written as CSV.
/// </summary>
public interface IConnectionRunner
{
    /// <summary>Runs csvsql against <see cref="CsvsqlConnectionRun.Options"/>' connection.</summary>
    /// <param name="run">What the run reads and writes.</param>
    /// <returns>The exit code.</returns>
    /// <exception cref="Snip.Csvkit.Agate.Csv.PythonException">What csvkit raises; csvsql's handler reports it and exits 1.</exception>
    int Run(CsvsqlConnectionRun run);
}
