namespace Snip.Miller.Verbs.Output;

/// <summary><c>split -m</c> and <c>split -g</c>: each record names its file, and the files stay open to be written by turns.</summary>
/// <param name="files">The files.</param>
/// <param name="nameFor">Names the file of the next record.</param>
/// <param name="standardError">Where mlr reports files that failed to close, except the first.</param>
internal sealed class SplitByNameWriter(OpenSplitFiles files, Func<MillerMap, string> nameFor, TextWriter standardError) : ISplitWriter
{
    /// <inheritdoc/>
    public void Write(MillerMap record) => files.Write(nameFor(record), record);

    /// <inheritdoc/>
    public void Close()
    {
        IReadOnlyList<string> failures = files.CloseAll();
        foreach (string failure in failures.Skip(1))
        {
            standardError.Write($"mlr: file-close error: {failure}\n");
        }

        if (failures.Count > 0)
        {
            throw new OutputVerbStoppedException($"mlr: file-close error: {failures[0]}\n");
        }
    }
}
