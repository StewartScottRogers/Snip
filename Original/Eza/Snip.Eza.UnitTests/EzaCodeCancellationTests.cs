using Snip.Command.Abstractions;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza;

/// <summary><c>--code</c> stops counting when the run is cancelled (ADR-0589).</summary>
[TestClass]
public sealed class EzaCodeCancellationTests
{
    [TestMethod]
    public void Run_CodeCancelledWhileCounting_ReadsNoMoreEntriesAndThrows()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-eza-code-cancel-");
        try
        {
            for (int number = 0; number < 20; number++)
            {
                File.WriteAllText(Path.Join(directory.FullName, $"f{number}.rs"), "fn main() {}\n");
            }

            using CancellationTokenSource cancellation = new();
            CancellingReader metadata = new(cancellation, directory.FullName);
            EzaCommand command = new(EzaHost.Process with { Metadata = metadata });
            using StringWriter output = new();
            using StringWriter error = new();
            SnipInvocation invocation = new(
                ["--code", directory.FullName], new NoStandardInputReader(), output, error, cancellation.Token);

            Assert.ThrowsExactly<OperationCanceledException>(() => command.Run(invocation));

            Assert.AreEqual(1, metadata.FileReadsAfterCancel);
            Assert.AreEqual(string.Empty, output.ToString());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Cancels the run at the first read of a file while counting, and counts the reads of files from then on.</summary>
    private sealed class CancellingReader(CancellationTokenSource cancellation, string directory) : IEntryMetadataReader
    {
        private readonly SystemEntryMetadataReader system = new();

        public int FileReadsAfterCancel { get; private set; }

        public EntryMetadata Read(string path)
        {
            EntryMetadata metadata = system.Read(path);
            if (metadata.Kind == EntryKind.File && path.StartsWith(directory, StringComparison.Ordinal))
            {
                cancellation.Cancel();
                FileReadsAfterCancel++;
            }

            return metadata;
        }
    }
}
