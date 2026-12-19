namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Files in a dictionary, written as mlr's buffered handlers write them: <c>&gt;</c> truncates when it
/// opens and writes from the start when it closes; <c>&gt;&gt;</c> appends when it closes. A path under
/// <c>nodir/</c> cannot be opened, and <c>fails-on-close.txt</c> cannot be closed.
/// </summary>
internal sealed class FakeOutputFiles : IDslOutputFiles
{
    public Dictionary<string, string> Contents { get; } = new(StringComparer.Ordinal);

    public TextWriter Open(string path, bool append)
    {
        if (path.StartsWith("nodir/", StringComparison.Ordinal))
        {
            throw new IOException($"open {path}: The system cannot find the path specified.");
        }

        if (!append)
        {
            this.Contents[path] = string.Empty;
        }

        return new FileWriter(this, path, append);
    }

    private sealed class FileWriter(FakeOutputFiles files, string path, bool append) : StringWriter
    {
        protected override void Dispose(bool disposing)
        {
            if (path == "fails-on-close.txt")
            {
                throw new IOException("write fails-on-close.txt: There is not enough space on the disk.");
            }

            string written = this.ToString();
            string existing = files.Contents.GetValueOrDefault(path, string.Empty);
            files.Contents[path] = append
                ? existing + written
                : written + existing[Math.Min(written.Length, existing.Length)..];
            base.Dispose(disposing);
        }
    }
}
