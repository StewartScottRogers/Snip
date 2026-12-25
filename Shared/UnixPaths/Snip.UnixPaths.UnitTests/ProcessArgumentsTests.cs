using System.Text;

namespace Snip.UnixPaths;

[TestClass]
public sealed class ProcessArgumentsTests
{
    private static readonly byte[][] StartedWith = [[.. "snip"u8], [.. "disk"u8], [.. "d"u8, 0xFF]];

    [TestMethod]
    public void WithBytesKept_InTheSnipExecutable_ReadsTheBytes() =>
        Assert.AreEqual("d\uDCFF", ProcessArguments.WithBytesKept(["d\uFFFD"], windows: false, "snip", () => ["snip", "disk", "d\uFFFD"], () => StartedWith).Single());

    [TestMethod]
    [DataRow("d\uFFFD", false, "snip-mcp", DisplayName = "the MCP server")]
    [DataRow("d\uFFFD", false, "MyProgram", DisplayName = "a program that uses the .NET API")]
    [DataRow("d\uFFFD", false, null, DisplayName = "a host without an assembly of its own")]
    [DataRow("d\uFFFD", true, "snip", DisplayName = "Windows")]
    [DataRow("d", false, "snip", DisplayName = "no argument that .NET changed")]
    public void WithBytesKept_Elsewhere_NeverLooksAtTheCommandLine(string argument, bool windows, string? program)
    {
        string[] arguments = [argument];

        IReadOnlyList<string> kept = ProcessArguments.WithBytesKept(
            arguments, windows, program, () => throw new InvalidOperationException("looked"), () => throw new InvalidOperationException("looked"));

        Assert.AreSame(arguments, kept);
    }

    [TestMethod]
    public void WithBytesKept_InThisTestHost_GivesTheArgumentsBack()
    {
        string[] arguments = ["d\uFFFD"];

        Assert.AreSame(arguments, ProcessArguments.WithBytesKept(arguments));
        Assert.ThrowsExactly<ArgumentNullException>(() => ProcessArguments.WithBytesKept(null!));
    }

    [TestMethod]
    public void NameOf_Program_IsItsAssemblysNameAndNullWithoutOne()
    {
        Assert.AreEqual("Snip.UnixPaths.UnitTests", ProcessArguments.NameOf(typeof(ProcessArgumentsTests).Assembly));
        Assert.IsNull(ProcessArguments.NameOf(null));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void ReadStartedWith_ThisProcess_EndsWithTheArgumentsDotNetGave()
    {
        string[] arguments = Environment.GetCommandLineArgs()[1..];

        IReadOnlyList<byte[]> startedWith = ProcessArguments.ReadStartedWith()!;

        CollectionAssert.AreEqual(arguments, startedWith.Skip(startedWith.Count - arguments.Length).Select(Encoding.UTF8.GetString).ToArray());
    }
}
