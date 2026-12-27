namespace Snip.Duff.Verification;

/// <summary>
/// Writes one cluster of duplicate files as duff's report does. Altered C# port of duff 0.5.2
/// <c>src/duffdriver.c</c> <c>report_cluster</c> and <c>src/duffutil.c</c>
/// <c>get_field_terminator</c>.
/// </summary>
/// <param name="options">The header format, <c>-e</c>, <c>-0</c> and how a path is shown. The header is the user's own text and is never changed.</param>
/// <param name="digestOfFile">
/// Returns a file's digest; called for the cluster's first file only when the header uses it.
/// </param>
public sealed class ClusterReport(ClusterReportOptions options, Func<DuffFile, byte[]> digestOfFile)
{
    private readonly bool headerUsesDigest = ClusterHeader.UsesDigest(options.HeaderFormat);

    private char Terminator => options.NullTerminate ? '\0' : '\n';

    /// <summary>
    /// Writes one cluster: in excess mode every file but the first; otherwise the header
    /// (when the format is not empty) and then every file, each followed by the terminator.
    /// </summary>
    /// <param name="output">Where the report is written.</param>
    /// <param name="cluster">The files of the cluster, in duff's order.</param>
    /// <param name="index">The cluster's index, from 1.</param>
    public void Write(TextWriter output, IReadOnlyList<DuffFile> cluster, int index)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(cluster);
        if (options.ExcessMode)
        {
            WriteFiles(output, cluster, 1);
            return;
        }

        if (options.HeaderFormat.Length > 0)
        {
            byte[] digest = headerUsesDigest ? digestOfFile(cluster[0]) : [];
            // Built first: the format is the user's own, and can hold bytes that are not UTF-8.
            using StringWriter header = new();
            ClusterHeader.Write(header, options.HeaderFormat, cluster.Count, index, cluster[0].Size, digest);
            options.WriteText(output, header.ToString());
            output.Write(Terminator);
        }

        WriteFiles(output, cluster, 0);
    }

    private void WriteFiles(TextWriter output, IReadOnlyList<DuffFile> cluster, int first)
    {
        for (int position = first; position < cluster.Count; position++)
        {
            string path = cluster[position].Path;
            options.WriteText(output, options.ShowControlsAsText ? ControlCharacterText.Format(path, options.NamesHoldBytes) : path);
            output.Write(Terminator);
        }
    }
}
