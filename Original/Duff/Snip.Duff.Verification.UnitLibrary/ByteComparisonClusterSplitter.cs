namespace Snip.Duff.Verification;

/// <summary>
/// duff's thorough mode (<c>-t</c>): splits a candidate cluster into clusters of files whose
/// bytes are identical. Altered C# port of duff 0.5.2 <c>src/duffdriver.c</c>
/// <c>process_clusters</c> and <c>src/dufffile.c</c> <c>compare_files</c> and
/// <c>compare_file_contents</c>.
/// </summary>
/// <param name="openFile">
/// Opens a file for reading; throws <see cref="IOException"/> or
/// <see cref="UnauthorizedAccessException"/> with the message duff's warning prints.
/// </param>
/// <param name="warnings">Where warnings go (stderr), as <c>duff: &lt;path&gt;: &lt;message&gt;</c>.</param>
/// <param name="quiet"><c>-q</c>: write no warnings.</param>
public sealed class ByteComparisonClusterSplitter(Func<string, Stream> openFile, TextWriter warnings, bool quiet)
{
    /// <summary>
    /// Splits <paramref name="candidates"/> into clusters of at least two identical files, in
    /// duff's order: each file not yet reported or unreadable gathers every later file equal
    /// to it. A file that cannot be opened or read is dropped with a warning.
    /// </summary>
    /// <param name="candidates">The candidate files, in the order duff collected them.</param>
    /// <returns>The clusters of identical files.</returns>
    public IReadOnlyList<IReadOnlyList<DuffFile>> Split(IReadOnlyList<DuffFile> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        FileStatus[] status = new FileStatus[candidates.Count];
        List<IReadOnlyList<DuffFile>> clusters = [];
        for (int first = 0; first < candidates.Count; first++)
        {
            if (status[first] == FileStatus.Unchecked)
            {
                List<DuffFile> cluster = GatherDuplicatesOf(candidates, status, first);
                if (cluster.Count > 0)
                {
                    clusters.Add(cluster);
                }
            }
        }

        return clusters;
    }

    private List<DuffFile> GatherDuplicatesOf(IReadOnlyList<DuffFile> candidates, FileStatus[] status, int first)
    {
        List<DuffFile> cluster = [];
        for (int second = first + 1; second < candidates.Count; second++)
        {
            if (status[second] != FileStatus.Unchecked)
            {
                continue;
            }

            if (AreIdentical(candidates, status, first, second))
            {
                if (cluster.Count == 0)
                {
                    cluster.Add(candidates[first]);
                    status[first] = FileStatus.Reported;
                }

                cluster.Add(candidates[second]);
                status[second] = FileStatus.Reported;
            }
            else if (status[first] == FileStatus.Invalid)
            {
                break;
            }
        }

        return cluster;
    }

    private bool AreIdentical(IReadOnlyList<DuffFile> candidates, FileStatus[] status, int first, int second)
    {
        if (candidates[first].Size != candidates[second].Size)
        {
            return false;
        }

        return candidates[first].Size == 0 || ContentsAreIdentical(candidates, status, first, second);
    }

    private bool ContentsAreIdentical(IReadOnlyList<DuffFile> candidates, FileStatus[] status, int first, int second)
    {
        using ByteReader? firstReader = TryOpen(candidates[first].Path);
        if (firstReader is null)
        {
            status[first] = FileStatus.Invalid;
            return false;
        }

        using ByteReader? secondReader = TryOpen(candidates[second].Path);
        if (secondReader is null)
        {
            status[second] = FileStatus.Invalid;
            return false;
        }

        long count = CountEqualBytes(firstReader, secondReader);
        MarkReadFailure(firstReader, candidates[first].Path, status, first);
        MarkReadFailure(secondReader, candidates[second].Path, status, second);
        return count == candidates[first].Size;
    }

    private static long CountEqualBytes(ByteReader firstReader, ByteReader secondReader)
    {
        long count = 0;
        for (; ; )
        {
            int firstByte = firstReader.Next();
            int secondByte = secondReader.Next();
            if (firstByte != secondByte || firstByte < 0)
            {
                return count;
            }

            count++;
        }
    }

    private ByteReader? TryOpen(string path)
    {
        try
        {
            return new ByteReader(openFile(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Warn(path, exception.Message);
            return null;
        }
    }

    private void MarkReadFailure(ByteReader reader, string path, FileStatus[] status, int position)
    {
        if (reader.Failure is not null)
        {
            Warn(path, reader.Failure);
            status[position] = FileStatus.Invalid;
        }
    }

    private void Warn(string path, string message)
    {
        if (!quiet)
        {
            warnings.Write($"duff: {path}: {message}\n");
        }
    }

    private enum FileStatus
    {
        Unchecked,
        Reported,
        Invalid,
    }

    // fgetc over a buffered stream: -1 at the end of the file or on a read error, which it keeps.
    private sealed class ByteReader(Stream stream) : IDisposable
    {
        private readonly BufferedStream buffered = new(stream);

        public string? Failure { get; private set; }

        public int Next()
        {
            try
            {
                return buffered.ReadByte();
            }
            catch (IOException exception)
            {
                Failure = exception.Message;
                return -1;
            }
        }

        public void Dispose() => buffered.Dispose();
    }
}
