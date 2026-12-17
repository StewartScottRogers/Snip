namespace Snip.Duff.Grouping;

/// <summary>An in-memory <see cref="IDuffFileContents"/> that counts opens and can fail opens and reads.</summary>
internal sealed class FakeDuffFileContents : IDuffFileContents
{
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> failReadAt = new(StringComparer.Ordinal);
    private readonly HashSet<string> denied = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> opens = new(StringComparer.Ordinal);

    public void Add(string path, byte[] contents) => files[path] = contents;

    public void FailReadAt(string path, int position) => failReadAt[path] = position;

    public void Deny(string path) => denied.Add(path);

    public int OpenCount(string path) => opens.GetValueOrDefault(path);

    public Stream OpenRead(string path)
    {
        opens[path] = OpenCount(path) + 1;
        if (denied.Contains(path))
        {
            throw new UnauthorizedAccessException($"denied: {path}");
        }

        if (!files.TryGetValue(path, out byte[]? contents))
        {
            throw new FileNotFoundException("missing", path);
        }

        return new FailingStream(contents, failReadAt.GetValueOrDefault(path, int.MaxValue));
    }

    private sealed class FailingStream(byte[] contents, int failAt) : Stream
    {
        private int position;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (position >= failAt)
            {
                throw new IOException("read failed");
            }

            int read = Math.Min(Math.Min(count, contents.Length - position), failAt - position);
            Array.Copy(contents, position, buffer, offset, read);
            position += read;
            return read;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
