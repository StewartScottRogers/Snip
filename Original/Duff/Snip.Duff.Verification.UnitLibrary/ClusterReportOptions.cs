namespace Snip.Duff.Verification;

/// <summary>The options that shape duff's cluster report.</summary>
/// <param name="HeaderFormat">The <c>-f</c> header format; empty prints no header.</param>
/// <param name="ExcessMode"><c>-e</c>: list all but the first file of each cluster, with no header.</param>
/// <param name="NullTerminate"><c>-0</c>: end each line with a null character instead of a newline.</param>
/// <param name="ShowControlsAsText">Whether the control characters of a path are written as text, as for a terminal (ADR-0415), rather than as they are.</param>
public sealed record ClusterReportOptions(string HeaderFormat, bool ExcessMode, bool NullTerminate, bool ShowControlsAsText)
{
    /// <summary>Whether a lone U+DC80 to U+DCFF in a path stands for a byte, as off Windows (ADR-0467).</summary>
    public bool NamesHoldBytes { get; init; }

    /// <summary>Writes a header or a path, which may hold the bytes of a name that is not UTF-8.</summary>
    public Action<TextWriter, string> WriteText { get; init; } = (output, text) => output.Write(text);
}
