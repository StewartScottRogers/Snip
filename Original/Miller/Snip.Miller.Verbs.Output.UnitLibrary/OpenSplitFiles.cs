namespace Snip.Miller.Verbs.Output;

/// <summary>
/// The files a <c>split -g</c> or <c>split -m</c> writes to by turns, at most 256 open at a time as in mlr 6.24.0
/// (<c>pkg/output/file_output_handlers.go</c>). To open one more, the least recently used is closed; a record for a
/// closed file opens it again to append, so a CSV file then gets its header a second time, as mlr's does.
/// </summary>
/// <param name="outputs">Opens the files.</param>
/// <param name="append">Whether a file is appended to when it is first opened.</param>
internal sealed class OpenSplitFiles(IVerbOutputs outputs, bool append)
{
    private const int MostOpenFiles = 256;

    private readonly Dictionary<string, LinkedListNode<OpenFile>> openByPath = new(StringComparer.Ordinal);
    private readonly LinkedList<OpenFile> leastRecentlyUsedFirst = [];
    private readonly HashSet<string> closedToMakeRoom = new(StringComparer.Ordinal);

    /// <summary>Writes a record to a file, opening the file if it is not open.</summary>
    /// <param name="path">The file.</param>
    /// <param name="record">The record.</param>
    /// <exception cref="IOException">The file cannot be opened.</exception>
    /// <exception cref="FormatException">The output format does not exist.</exception>
    public void Write(string path, MillerMap record)
    {
        if (this.openByPath.TryGetValue(path, out LinkedListNode<OpenFile>? node))
        {
            this.leastRecentlyUsedFirst.Remove(node);
        }
        else
        {
            node = this.Open(path);
        }

        this.leastRecentlyUsedFirst.AddLast(node);
        node.Value.Output.Write(record);
    }

    /// <summary>Closes every open file, also when one of them fails.</summary>
    /// <returns>Why files could not be closed, one message for each.</returns>
    public IReadOnlyList<string> CloseAll()
    {
        List<string> failures = [.. this.leastRecentlyUsedFirst.Select(file => CloseFailure(file.Output)).OfType<string>()];
        this.leastRecentlyUsedFirst.Clear();
        this.openByPath.Clear();
        return failures;
    }

    private static string? CloseFailure(IVerbRecordOutput output)
    {
        try
        {
            output.Close();
            return null;
        }
        catch (IOException exception)
        {
            return exception.Message;
        }
    }

    private LinkedListNode<OpenFile> Open(string path)
    {
        if (this.openByPath.Count == MostOpenFiles)
        {
            this.CloseLeastRecentlyUsed();
        }

        LinkedListNode<OpenFile> node = new(new OpenFile(path, outputs.OpenFile(path, append || this.closedToMakeRoom.Remove(path))));
        this.openByPath.Add(path, node);
        return node;
    }

    // mlr ignores a failure here too; what the writer found wrong it has already said on standard error.
    private void CloseLeastRecentlyUsed()
    {
        OpenFile file = this.leastRecentlyUsedFirst.First!.Value;
        this.leastRecentlyUsedFirst.RemoveFirst();
        this.openByPath.Remove(file.Path);
        this.closedToMakeRoom.Add(file.Path);
        CloseFailure(file.Output);
    }

    private sealed record OpenFile(string Path, IVerbRecordOutput Output);
}
