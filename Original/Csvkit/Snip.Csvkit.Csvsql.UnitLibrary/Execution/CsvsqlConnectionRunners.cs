using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Csvsql.Execution;

/// <summary>The <see cref="IConnectionRunner"/> csvsql uses.</summary>
public static class CsvsqlConnectionRunners
{
    /// <summary>Gets the runner <c>CsvsqlTool.Run</c> uses when none is given: the real disk and clock.</summary>
    public static IConnectionRunner Default { get; } = new DatabaseConnectionRunner(TimeProvider.System, new DiskSqliteFileStore());
}
