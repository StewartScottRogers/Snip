using System.Text;

namespace Snip.UnixPaths;

[TestClass]
public sealed class CommandLineBytesTests
{
    [TestMethod]
    [DataRow("snip\0disk\0a\0", "snip|disk|a")]
    [DataRow("snip\0disk\0\0", "snip|disk|", DisplayName = "an empty argument at the end")]
    [DataRow("snip\0disk\0\0\0a\nb\0", "snip|disk|||a\nb", DisplayName = "empty arguments and a line feed")]
    public void Split_CommandLine_GivesEachArgument(string commandLine, string expected) =>
        Assert.AreEqual(expected, string.Join('|', CommandLineBytes.Split(Encoding.UTF8.GetBytes(commandLine))!.Select(Encoding.UTF8.GetString)));

    [TestMethod]
    [DataRow("")]
    [DataRow("snip\0disk\0a")]
    public void Split_CommandLineCutShort_IsNull(string commandLine) => Assert.IsNull(CommandLineBytes.Split(Encoding.UTF8.GetBytes(commandLine)));

    [TestMethod]
    public void Restore_BytesThatAreNotUtf8_AreKeptAndEveryOtherArgumentIsDotNetsOwn()
    {
        string[] arguments = ["", "new\nline", "d\uFFFD", "real\uFFFD", "both\uFFFD\uFFFD", "\uFFFD-x", "-i", "\uFEFFé\U0001F600", ""];
        byte[][] bytes = [[], [.. "new\nline"u8], [.. "d"u8, 0xFF], [.. "real\uFFFD"u8], [.. "both\uFFFD"u8, 0xFE], [0xFF, .. "-x"u8], [.. "-i"u8], [.. "\uFEFFé\U0001F600"u8], []];

        IReadOnlyList<string> restored = CommandLineBytes.Restore(arguments, ["/opt/snip", "disk", .. arguments], [[.. "snip"u8], [.. "disk"u8], .. bytes]);

        CollectionAssert.AreEqual(new[] { "", "new\nline", "d\uDCFF", "real\uFFFD", "both\uFFFD\uDCFE", "\uDCFF-x", "-i", "\uFEFFé\U0001F600", "" }, restored.ToArray());
    }

    [TestMethod]
    public void Restore_StartedThroughAHost_SkipsTheHostAndItsOptions()
    {
        IReadOnlyList<string> restored = CommandLineBytes.Restore(
            ["d\uFFFD"], ["/opt/snip.dll", "disk", "d\uFFFD"], [[.. "dotnet"u8], [.. "exec"u8], [.. "snip.dll"u8], [.. "disk"u8], [.. "d"u8, 0xFF]]);

        Assert.AreEqual("d\uDCFF", restored.Single());
    }

    // Measured: for ED B2 80 and F4 90 80 80 the CoreCLR gives a program one U+FFFD less than Native AOT and Encoding.UTF8 do.
    [TestMethod]
    [DataRow("EDB280", 2)]
    [DataRow("EDB280", 3)]
    [DataRow("F4908080", 3)]
    [DataRow("F4908080", 4)]
    [DataRow("E282", 1)]
    [DataRow("C0AF", 2)]
    public void Restore_AnyNumberOfReplacementCharactersForOneRun_AgreesWithTheBytes(string bytes, int count)
    {
        string argument = new('\uFFFD', count);

        IReadOnlyList<string> restored = CommandLineBytes.Restore([argument], ["snip", "disk", argument], [[.. "snip"u8], [.. "disk"u8], Convert.FromHexString(bytes)]);

        Assert.AreEqual(bytes, Convert.ToHexString(PathBytes.Of(restored.Single())));
    }

    [TestMethod]
    [DataRow("snip disk a\uFFFD", "snip|disk|b\u00FF", DisplayName = "another text")]
    [DataRow("snip disk a\uFFFD", "snip|list|a\u00FF", DisplayName = "another command")]
    [DataRow("snip disk a\uFFFD", "disk|a\u00FF", DisplayName = "fewer arguments than .NET gave")]
    [DataRow("snip disk a\uFFFD", "snip|disk|a\u00FF|", DisplayName = "one argument more at the end")]
    [DataRow("snip disk x a\uFFFD", "snip|disk|x|a\u00FF", DisplayName = "the process has more arguments than the call")]
    [DataRow("snip a\uFFFD", "snip|a\u00FF", DisplayName = "the process has fewer arguments than the call")]
    [DataRow("snip disk b\uFFFD", "snip|disk|b\u00FF", DisplayName = "the call's arguments are not the process's")]
    public void Restore_ReadingsThatDoNotAgreeOneToOne_ChangesNothing(string processArguments, string startedWith)
    {
        string[] arguments = ["a\uFFFD"];

        IReadOnlyList<string> restored = CommandLineBytes.Restore(arguments, processArguments.Split(' '), [.. startedWith.Split('|').Select(Encoding.Latin1.GetBytes)]);

        Assert.AreSame(arguments, restored);
    }

    [TestMethod]
    public void Restore_BytesThatCannotBeRead_ChangesNothing()
    {
        string[] arguments = ["a\uFFFD"];

        Assert.AreSame(arguments, CommandLineBytes.Restore(arguments, ["snip", "disk", "a\uFFFD"], null));
    }
}
