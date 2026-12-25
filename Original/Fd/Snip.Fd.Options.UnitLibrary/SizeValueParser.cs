using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>Parses an <c>-S</c>/<c>--size</c> value as clap does for fd, through fd's own size parser.</summary>
internal static class SizeValueParser
{
    /// <summary>The usage token of <c>-S</c>/<c>--size</c>.</summary>
    public const string SizeUsage = "--size <size>";

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <returns>The constraint.</returns>
    /// <exception cref="FdCommandLineException">The value is not a size constraint, or is one past 64 bits: clap's invalid value error, exit 2.</exception>
    public static SizeConstraint Parse(string value) =>
        SizeConstraint.TryParse(value, out SizeConstraint? constraint)
            ? constraint!
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '{SizeUsage}': '{value}' is not a valid size constraint. See 'fd --help'.");
}
