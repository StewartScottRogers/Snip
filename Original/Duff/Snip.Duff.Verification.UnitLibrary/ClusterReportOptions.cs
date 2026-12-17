namespace Snip.Duff.Verification;

/// <summary>The options that shape duff's cluster report.</summary>
/// <param name="HeaderFormat">The <c>-f</c> header format; empty prints no header.</param>
/// <param name="ExcessMode"><c>-e</c>: list all but the first file of each cluster, with no header.</param>
/// <param name="NullTerminate"><c>-0</c>: end each line with a null character instead of a newline.</param>
public sealed record ClusterReportOptions(string HeaderFormat, bool ExcessMode, bool NullTerminate);
