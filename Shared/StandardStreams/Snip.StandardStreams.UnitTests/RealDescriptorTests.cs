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
