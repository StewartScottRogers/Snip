using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit;

/// <summary>A cancelled run stops at its next read of a file, and saves no database file (ADR-0589).</summary>
[TestClass]
public sealed class CsvkitCancellationTests
{
    [TestMethod]
    public void Run_CancelledWhileAFileIsRead_ReadsNoMoreOfItAndClosesIt()
    {
        using CancellationTokenSource cancellation = new();
        using CancellingStream file = new(new byte[1 << 20], cancellation);
        using StringWriter output = new();
        using StringWriter error = new();
        CsvkitCommand command = Command(_ => file);
        SnipInvocation invocation = new(["csvcut", "-c", "1", "large.csv"], TextReader.Null, output, error, cancellation.Token);

        Assert.ThrowsExactly<OperationCanceledException>(() => command.Run(invocation));

        Assert.AreEqual(1, file.Reads);
        Assert.IsTrue(file.IsClosed);
        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void Run_CsvsqlInsertCancelledAtItsSecondFile_LeavesTheDatabaseFileAsItWas()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-csv-cancel-");
        try
        {
            string first = Path.Join(directory.FullName, "first.csv");
            string second = Path.Join(directory.FullName, "second.csv");
            string database = Path.Join(directory.FullName, "kept.db");
            File.WriteAllText(first, "a,b\n1,2\n");
            File.WriteAllText(second, "a,b\n3,4\n");
            string url = "sqlite:///" + database.Replace('\\', '/');
            Run(Command(PythonFileOpening.OpenForReading), ["csvsql", "--db", url, "--insert", "--tables", "kept", first], CancellationToken.None);
            byte[] before = File.ReadAllBytes(database);
            using CancellationTokenSource cancellation = new();
            CsvkitCommand command = Command(path =>
            {
                if (path == second)
                {
                    cancellation.Cancel();
                }

                return PythonFileOpening.OpenForReading(path);
            });

            Assert.ThrowsExactly<OperationCanceledException>(() => Run(command, ["csvsql", "--db", url, "--insert", "--tables", "one,two", first, second], cancellation.Token));

            CollectionAssert.AreEqual(before, File.ReadAllBytes(database));
            Assert.HasCount(3, directory.GetFiles());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static CsvkitCommand Command(Func<string, Stream> openFile) =>
        new(_ => new CsvkitToolEnvironment(_ => null, false, false, 0, openFile), new DiskArgumentFileSystem(), isWindows: false, new DiskSqliteFileStore());

    private static void Run(CsvkitCommand command, string[] arguments, CancellationToken cancellation)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, cancellation));
        Assert.AreEqual(string.Empty, error.ToString());
    }

    /// <summary>A file whose first read cancels the run.</summary>
    private sealed class CancellingStream(byte[] bytes, CancellationTokenSource cancellation) : MemoryStream(bytes)
    {
        public int Reads { get; private set; }

        public bool IsClosed { get; private set; }

        public override int Read(Span<byte> buffer)
        {
            Reads++;
            cancellation.Cancel();
            return base.Read(buffer[..Math.Min(buffer.Length, 1024)]);
        }

        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, count);

        protected override void Dispose(bool disposing)
        {
            IsClosed = true;
            base.Dispose(disposing);
        }
    }
}
