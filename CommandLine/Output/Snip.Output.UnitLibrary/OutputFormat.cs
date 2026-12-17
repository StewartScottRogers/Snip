namespace Snip.Output;

/// <summary>The form a command writes its results in, chosen by <c>--output text|json</c>.</summary>
public enum OutputFormat
{
    /// <summary>The upstream's own text output, byte for byte (the default, ADR-0002).</summary>
    Text,

    /// <summary>One JSON value per line: Snip's extension where the upstream has no JSON output.</summary>
    Json,
}
