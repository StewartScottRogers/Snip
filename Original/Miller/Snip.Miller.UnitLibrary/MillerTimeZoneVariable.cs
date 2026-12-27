using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// The environment variables as the DSL's <c>ENV</c> sees them, where mlr 6.24.0 stops as soon as <c>TZ</c> is given a
/// value that names no time zone: at the start of a run, and when a program assigns <c>ENV["TZ"]</c>.
/// </summary>
/// <param name="variables">The variables.</param>
/// <param name="timeZones">Finds a zone by name.</param>
internal sealed class MillerTimeZoneVariable(IDslEnvironmentVariables variables, IMillerTimeZoneLookup timeZones) : IDslEnvironmentVariables
{
    private const string Name = "TZ";

    /// <summary>Checks the value <c>TZ</c> has now.</summary>
    /// <returns>mlr's error line, or <see langword="null"/> when <c>TZ</c> is unset, empty or names a zone.</returns>
    public string? Error() => this.ErrorFor(variables.Get(Name) ?? string.Empty);

    /// <inheritdoc/>
    public string? Get(string name) => variables.Get(name);

    /// <inheritdoc/>
    /// <exception cref="MillerDslException"><c>TZ</c> is given a value that names no time zone.</exception>
    public void Set(string name, string value)
    {
        if (name == Name && this.ErrorFor(value) is string error)
        {
            throw new MillerDslException(error) { WritesEarlierOutput = true };
        }

        variables.Set(name, value);
    }

    /// <inheritdoc/>
    public void Unset(string name) => variables.Unset(name);

    private string? ErrorFor(string value) =>
        this.NamesAZone(value.StartsWith(':') ? value[1..] : value) ? null : $"mlr: TZ environment variable appears malformed: \"{value}\"\n";

    /// <summary>Go knows the empty name (UTC) and <c>Local</c> by itself; the lookup finds the others, <c>UTC</c> too.</summary>
    private bool NamesAZone(string name) =>
        name.Length == 0 || name == "Local" || timeZones.FindDatabaseZone(name) is not null || timeZones.FindTimeZone(name) is not null;
}
