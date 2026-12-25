using Snip.Output;

namespace Snip.Fd.Options;

/// <summary>Parses a <c>-c</c>/<c>--color</c> value as clap does for fd: <c>auto</c>, <c>always</c> or <c>never</c>, case-sensitive.</summary>
internal static class ColorValueParser
{
    /// <summary>The usage token of <c>-c</c>/<c>--color</c>.</summary>
    public const string ColorUsage = "--color <when>";

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <returns>The colour choice.</returns>
    /// <exception cref="FdCommandLineException">The value is empty or none of the three: clap's error, exit 2.</exception>
    public static ColorChoice Parse(string value) => WhenValueParser.Parse(value, ColorUsage) switch
    {
        FdWhen.Always => ColorChoice.Always,
        FdWhen.Never => ColorChoice.Never,
        _ => ColorChoice.Auto,
    };
}
