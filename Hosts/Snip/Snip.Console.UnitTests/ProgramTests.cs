using System.Text;
using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.StandardStreams;

namespace Snip.Console;

[TestClass]
public sealed class ProgramTests
{
    [TestMethod]
    [DataRow("--version")]
    [DataRow("json", "--version")]
    public void Main_Version_Succeeds(params string[] arguments)
    {
        // Main may replace the console streams of the whole process, here the test host.
        TextReader input = System.Console.In;
        TextWriter output = System.Console.Out;
        TextWriter error = System.Console.Error;
        try
        {
            int exitCode = Program.Main(arguments);

            Assert.AreEqual(SnipExitCodes.Success, exitCode);
        }
        finally
        {
            System.Console.SetIn(input);
            System.Console.SetOut(output);
            System.Console.SetError(error);
        }
    }

    [TestMethod]
    public void EscapesActFor_EachCommand_IsTrueWhereItsUpstreamHasTheConsoleActOnThem()
    {
        string[] acting = [.. CommandCatalogue.All.Select(command => command.Name).Where(name => Program.EscapesActFor([name, "--help"])).Order(StringComparer.Ordinal)];

        CollectionAssert.AreEqual(new[] { "data", "disk", "find", "json", "list", "search", "view" }, acting);
        Assert.IsFalse(Program.EscapesActFor([]));
        Assert.IsFalse(Program.EscapesActFor(["--help", "find"]));
    }

    private static Stream StreamThatMustNotBeOpened() =>
        throw new AssertFailedException("A standard stream left on the console must not be reopened.");

    [TestMethod]
    public void Utf8WriterWhenRedirected_Redirected_WritesUtf8WithoutByteOrderMark()
    {
        using MemoryStream standardOutput = new();

        TextWriter writer = Program.Utf8WriterWhenRedirected(true, () => standardOutput, TextWriter.Null);
        writer.Write("\u2508\u258C\u00B7\u00B7\u00E9");

        byte[] expected = [0xE2, 0x94, 0x88, 0xE2, 0x96, 0x8C, 0xC2, 0xB7, 0xC2, 0xB7, 0xC3, 0xA9];
        CollectionAssert.AreEqual(expected, standardOutput.ToArray());
    }

    [TestMethod]
    public void Utf8WriterWhenRedirected_NotRedirected_KeepsTheConsoleWriter()
    {
        using StringWriter consoleWriter = new();

        TextWriter writer = Program.Utf8WriterWhenRedirected(false, StreamThatMustNotBeOpened, consoleWriter);

        Assert.AreSame(consoleWriter, writer);
    }

    [TestMethod]
    public void Utf8ReaderWhenRedirected_Redirected_ReadsUtf8()
    {
        using MemoryStream standardInput = new([0xC3, 0xA9, 0x0A]);

        TextReader reader = Program.Utf8ReaderWhenRedirected(true, () => standardInput, TextReader.Null);

        Assert.AreEqual("\u00E9", reader.ReadLine());
    }

    [TestMethod]
    public void Utf8ReaderWhenRedirected_Redirected_KeepsAByteOrderMarkAsInput()
    {
        using MemoryStream standardInput = new([0xEF, 0xBB, 0xBF, 0x61, 0x0A]);

        TextReader reader = Program.Utf8ReaderWhenRedirected(true, () => standardInput, TextReader.Null);

        Assert.AreEqual("\uFEFFa", reader.ReadLine());
    }

    [TestMethod]
    public void Utf8ReaderWhenRedirected_NotRedirected_KeepsTheConsoleReader()
    {
        using StringReader consoleReader = new(string.Empty);

        TextReader reader = Program.Utf8ReaderWhenRedirected(false, StreamThatMustNotBeOpened, consoleReader);

        Assert.AreSame(consoleReader, reader);
    }

    [TestMethod]
    public void Utf8WriterWhenRedirected_Redirected_FlushesEveryWrite()
    {
        using MemoryStream standardOutput = new();

        TextWriter writer = Program.Utf8WriterWhenRedirected(true, () => standardOutput, TextWriter.Null);
        writer.Write('a');

        Assert.AreEqual(1L, standardOutput.Length);
        Assert.AreEqual(Encoding.UTF8.CodePage, writer.Encoding.CodePage);
    }

    [TestMethod]
    public void RunWhileOutputIsRead_ReaderStays_GivesTheCommandsExitCode() =>
        Assert.AreEqual(7, Program.RunWhileOutputIsRead(() => 7));

    [TestMethod]
    public void RunWhileOutputIsRead_ReaderGoes_EndsWithSuccess() =>
        Assert.AreEqual(SnipExitCodes.Success, Program.RunWhileOutputIsRead(() => throw new OutputReaderGoneException()));

    [TestMethod]
    public void RunWhileOutputIsRead_AnotherWriteFailure_IsNotHidden() =>
        Assert.ThrowsExactly<IOException>(() => Program.RunWhileOutputIsRead(() => throw new IOException("The disk is full.")));
}
