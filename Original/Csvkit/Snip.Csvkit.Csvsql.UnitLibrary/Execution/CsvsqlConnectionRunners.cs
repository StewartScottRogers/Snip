namespace Snip.Csvkit.Csvsql.Execution;

/// <summary>
/// The <see cref="IConnectionRunner"/> csvsql uses. Until BL-332 ports the connection branch, it is
/// <see cref="NotYetPortedConnectionRunner"/>, which says so rather than describe the branch as working.
/// </summary>
public static class CsvsqlConnectionRunners
{
    /// <summary>Gets the runner <c>CsvsqlTool.Run</c> uses when none is given.</summary>
    public static IConnectionRunner Default { get; } = new NotYetPortedConnectionRunner();
}
