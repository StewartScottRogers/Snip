using System.IO.Pipes;

namespace Snip.StandardStreams;

/// <summary>The descriptor of the platform the tests run on, over a pipe or a temporary file of the test's own.</summary>
[TestClass]
public sealed class RealDescriptorTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Write_ReaderOfThePipeGoneOnWindows_Throws() => AssertAGoneReaderIsReported();

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_ReaderOfThePipeGoneOffWindows_Throws() => AssertAGoneReaderIsReported();

    // Linux alone has a device that is always full.
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public void Write_DiskFull_ThrowsWithTheSystemsNumber()
    {
        using FileStream full = new("/dev/full", FileMode.Open, FileAccess.Write);
        using DescriptorStream stream = new(OpenDescriptor(full.SafeFileHandle.DangerousGetHandle()), FileAccess.Write, reportsGoneReader: true);

        OutputWriteFailedException failure = Assert.ThrowsExactly<OutputWriteFailedException>(() => stream.Write("a"u8));

        Assert.AreEqual(28, failure.HResult);
    }

    // As when a command appends to a file that a child process also writes to: each write goes where the last one ended.
    [TestMethod]
    public void Write_FileSharedWithAnotherWriter_WritesWhereTheOtherEnded()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "before ");
            using (FileStream file = new(path, FileMode.Append, FileAccess.Write))
            {
                nint handle = file.SafeFileHandle.DangerousGetHandle();
                using DescriptorStream first = new(OpenDescriptor(handle), FileAccess.Write, reportsGoneReader: true);
                using DescriptorStream second = new(OpenDescriptor(handle), FileAccess.Write, reportsGoneReader: true);

                first.Write("one "u8);
                second.Write("two "u8);
                first.Write("three"u8);
            }

            Assert.AreEqual("before one two three", File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void FindPipeName_NamedPipe_GivesItWhole()
    {
        string name = $"msys-{Guid.NewGuid():N}-pty0-to-master";
        using NamedPipeServerStream server = new(name, PipeDirection.In);
        using NamedPipeClientStream client = new(".", name, PipeDirection.Out);
        client.Connect();

        Assert.AreEqual(@"\" + name, OpenDescriptor(client.SafePipeHandle.DangerousGetHandle()).FindPipeName());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void FindPipeName_FileNamedAsATerminalsPipe_IsNull()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            using FileStream file = File.Create(Path.Combine(folder, "msys-1-pty0-to-master"));

            Assert.IsNull(OpenDescriptor(file.SafeFileHandle.DangerousGetHandle()).FindPipeName());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // No handle, INVALID_HANDLE_VALUE, and one that was never opened, as a closed one is.
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(0x7FFFFFF0)]
    [OSCondition(OperatingSystems.Windows)]
    public void FindPipeName_HandleThatIsNotOpen_IsNull(int handle)
    {
        Assert.IsNull(OpenDescriptor(handle).FindPipeName());
    }

    // The system then holds the question back until the read ends, which would otherwise be never.
    [TestMethod]
    [Timeout(60_000)]
    [OSCondition(OperatingSystems.Windows)]
    public void FindPipeName_ReadWaitingOnTheSamePipe_GivesUp()
    {
        string name = $"msys-{Guid.NewGuid():N}-pty0-to-master";
        using NamedPipeServerStream server = new(name, PipeDirection.InOut);
        using NamedPipeClientStream client = new(".", name, PipeDirection.InOut);
        client.Connect();
        server.WaitForConnection();
        Thread reader = new(() => client.ReadByte()) { IsBackground = true };
        reader.Start();

        IStandardDescriptor descriptor = OpenDescriptor(client.SafePipeHandle.DangerousGetHandle());
        bool gaveUp = SpinWait.SpinUntil(() => descriptor.FindPipeName() is null, TimeSpan.FromSeconds(50)); // Named until the read has begun.
        server.WriteByte(1);
        reader.Join();

        Assert.IsTrue(gaveUp);
    }

    private static void AssertAGoneReaderIsReported()
    {
        using AnonymousPipeServerStream pipe = new(PipeDirection.Out);
        using DescriptorStream stream = new(OpenDescriptor(pipe.SafePipeHandle.DangerousGetHandle()), FileAccess.Write, reportsGoneReader: true);
        stream.Write("read by nobody"u8);
        pipe.DisposeLocalCopyOfClientHandle();

        Assert.ThrowsExactly<OutputReaderGoneException>(() => stream.Write("a"u8));
        Assert.ThrowsExactly<OutputReaderGoneException>(() => stream.Write("b"u8));
    }

    private static IStandardDescriptor OpenDescriptor(nint handle) =>
        OperatingSystem.IsWindows() ? new WindowsStandardDescriptor(handle) : new UnixStandardDescriptor((int)handle);
}
