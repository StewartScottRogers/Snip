namespace Snip.Csvkit;

/// <summary>
/// What <c>snip csv</c> writes when its first operand names no csvkit tool (ADR-0067): a usage line naming the
/// tools, then an error line in argparse's own words, on standard error, and exit code 2, argparse's usage error.
/// </summary>
internal static class CsvkitToolUsage
{
    /// <summary>The exit code argparse gives a usage error.</summary>
    public const int UsageError = 2;

    /// <summary>Gets the usage line, ending in a newline.</summary>
    public static string UsageLine { get; } = $"usage: snip csv {{{string.Join(',', CsvkitTools.Names)}}} [arguments ...]\n";

    /// <summary>Reports that no tool was named.</summary>
    /// <param name="error">Standard error.</param>
    /// <returns>2.</returns>
    public static int ReportMissingTool(TextWriter error)
    {
        error.Write(UsageLine);
        error.Write("snip csv: error: the following arguments are required: tool\n");
        return UsageError;
    }

    /// <summary>Reports that the first operand is not a csvkit tool's name.</summary>
    /// <param name="error">Standard error.</param>
    /// <param name="toolName">The operand.</param>
    /// <returns>2.</returns>
    public static int ReportUnknownTool(TextWriter error, string toolName)
    {
        error.Write(UsageLine);
        error.Write($"snip csv: error: argument tool: invalid choice: '{toolName}' (choose from {string.Join(", ", CsvkitTools.Names)})\n");
        return UsageError;
    }
}
