namespace Snip.Output;

/// <summary>Reads the value of Snip's <c>--output text|json</c> extension.</summary>
public static class OutputFormatParser
{
    /// <summary>Reads an <c>--output</c> value. Only the exact words <c>text</c> and <c>json</c> are accepted.</summary>
    /// <param name="value">The value typed after <c>--output</c>, or <see langword="null"/> when the option was not given.</param>
    /// <param name="format">The format read; <see cref="OutputFormat.Text"/> when the option was not given or its value is not accepted.</param>
    /// <returns><see langword="true"/> when the option was not given or its value is accepted.</returns>
    public static bool TryParse(string? value, out OutputFormat format)
    {
        format = value == "json" ? OutputFormat.Json : OutputFormat.Text;
        return value is null or "text" or "json";
    }
}
