using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>Parses an <c>-o</c>/<c>--owner</c> value as clap does for fd, through fd's own owner parser.</summary>
internal static class OwnerValueParser
{
    /// <summary>The usage token of <c>-o</c>/<c>--owner</c>.</summary>
    public const string OwnerUsage = "--owner <user:group>";

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="accounts">Resolves a user or group name that is not a number.</param>
    /// <returns>The filter, or <see langword="null"/> for a value that checks nothing (<c>""</c> or <c>":"</c>).</returns>
    /// <exception cref="FdCommandLineException">The value is not a valid owner: clap's invalid value error, exit 2.</exception>
    public static OwnerFilter? Parse(string value, IAccountLookup accounts) =>
        OwnerFilter.TryParse(value, accounts, out OwnerFilter? filter, out string? error)
            ? filter
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '{OwnerUsage}': {error}");
}
