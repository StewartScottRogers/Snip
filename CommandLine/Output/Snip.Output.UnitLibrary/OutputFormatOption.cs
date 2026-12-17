namespace Snip.Output;

/// <summary>Reads the value of <c>--output</c>: <c>text</c> or <c>json</c>, exactly as written.</summary>
public static class OutputFormatOption
{
    /// <summary>The values <c>--output</c> accepts, in the order help lists them.</summary>
    public static IReadOnlyList<string> AcceptedValues { get; } = ["text", "json"];

    /// <summary>Reads one <c>--output</c> value.</summary>
    /// <param name="value">The option's value as given on the command line.</param>
    /// <param name="format">The format it names, or <see cref="OutputFormat.Text"/> when it names none.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is <c>text</c> or <c>json</c>.</returns>
    public static bool TryParse(string value, out OutputFormat format)
    {
        ArgumentNullException.ThrowIfNull(value);
        format = value == "json" ? OutputFormat.Json : OutputFormat.Text;
        return value is "text" or "json";
    }
}
