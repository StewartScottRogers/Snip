namespace Snip.Output;

/// <summary>The formats Snip's <c>--output</c> extension chooses between.</summary>
public enum OutputFormat
{
    /// <summary>The upstream's own output, which is the default (ADR-0002).</summary>
    Text,

    /// <summary>One JSON value per line.</summary>
    Json,
}
