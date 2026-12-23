using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>Files in memory by path. One that is not here is missing.</summary>
internal sealed class FakeViewedFiles : IViewedFiles
{
    private readonly Dictionary<string, Func<ViewedFileOpening>> files = [];

    /// <summary>Every file opened, in order.</summary>
    public List<ClosingStream> Opened { get; } = [];

    public FakeViewedFiles Add(string path, byte[] content) => AddOpening(path, () => Track(new ClosingStream(content)));

    public FakeViewedFiles Add(string path, string content) => Add(path, Encoding.UTF8.GetBytes(content));

    /// <summary>Adds a file whose reads fail once <paramref name="content"/> has been read.</summary>
    public FakeViewedFiles AddFailing(string path, byte[] content, Exception failure) =>
        AddOpening(path, () => Track(new ClosingStream(content) { Failure = failure }));

    public FakeViewedFiles AddOpening(string path, Func<ViewedFileOpening> open)
    {
        files[path] = open;
        return this;
    }

    public ViewedFileOpening Open(string path) => files.TryGetValue(path, out Func<ViewedFileOpening>? open) ? open() : new ViewedFileOpening(null, $"stat {path}: gone");

    public string ReasonOf(Exception failure) => failure.Message;

    private ViewedFileOpening Track(ClosingStream stream)
    {
        Opened.Add(stream);
        return new ViewedFileOpening(stream, null);
    }

    /// <summary>A file in memory that knows whether it was closed and how much was read of it.</summary>
    internal sealed class ClosingStream(byte[] content) : MemoryStream(content)
    {
        public bool IsClosed { get; private set; }

        public Exception? Failure { get; init; }

        public long BytesRead { get; private set; }

        public override int Read(Span<byte> buffer)
        {
            int read = base.Read(buffer);
            BytesRead += read;
            return read == 0 && Failure is not null ? throw Failure : read;
        }

        protected override void Dispose(bool disposing)
        {
            IsClosed = true;
            base.Dispose(disposing);
        }
    }
}
