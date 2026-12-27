using Snip.Eza.Git.Repos;
using Snip.Eza.Listing;
using Snip.Eza.Metadata;

namespace Snip.Eza;

/// <summary>
/// Pins that at a terminal nothing <c>snip list</c> takes from the disk or its arguments reaches it as a control character, and
/// that elsewhere the same text is eza's bytes (ADR-0415). NTFS takes a C1 control in a name, so those files are real; ESC
/// comes from the fixture's fakes.
/// </summary>
[TestClass]
public sealed class EzaTerminalTextTests
{
    private const string Raw = "\u001b\u009b";
    private const string Shown = "\\u{1b}\\u{9b}";

    [TestMethod]
    [DataRow(true, "h\\u{85}:\nn\\u{9f}\n")]
    [DataRow(false, "h\u0085:\nn\u009f\n")]
    public void Run_C1InAHeadingAndAName_IsEscapedAtATerminalAlone(bool isTerminal, string expected)
    {
        using EzaFixture fixture = new() { OutputIsTerminal = isTerminal };
        string directory = Directory.CreateDirectory(fixture.PathOf("h\u0085")).FullName;
        File.WriteAllText(Path.Join(directory, "n\u009f"), string.Empty);

        (_, string output, _) = fixture.Run("-1", "--color=never", "--no-quotes", directory, fixture.PathOf("empty"));

        StringAssert.Contains(output, expected.Replace("h", fixture.Root + Path.DirectorySeparatorChar + "h", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, "\\u{85}")]
    [DataRow(false, "\u0085")]
    public void Run_C1InAFilesParentAndName_IsEscapedAtATerminalAlone(bool isTerminal, string shown)
    {
        using EzaFixture fixture = new() { OutputIsTerminal = isTerminal };
        string directory = Directory.CreateDirectory(fixture.PathOf("p\u0085")).FullName;
        string file = Path.Join(directory, "f\u0085");
        File.WriteAllText(file, string.Empty);

        (_, string output, _) = fixture.Run("-1", "--color=never", "--no-quotes", file);

        Assert.AreEqual($"{fixture.Root}{Path.DirectorySeparatorChar}p{shown}{Path.DirectorySeparatorChar}f{shown}\n", output);
    }

    [TestMethod]
    [DataRow(true, "a\\u{9b}  c\nb        d\n")]
    [DataRow(false, "a\u009b  b  c  d\n")]
    public void Run_GridWithAC1Name_CountsTheEscapeInTheWidth(bool isTerminal, string expected)
    {
        using EzaFixture fixture = new() { OutputIsTerminal = isTerminal, TerminalWidth = 12 };
        string directory = Directory.CreateDirectory(fixture.PathOf("grid")).FullName;
        foreach (string name in new[] { "a\u009b", "b", "c", "d" })
        {
            File.WriteAllText(Path.Join(directory, name), string.Empty);
        }

        (_, string output, _) = fixture.Run("--color=never", "-w", "12", directory);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(true, "user." + Shown + ": <empty>")]
    [DataRow(false, "user." + Raw + ": <empty>")]
    public void Run_ControlsInAnAttributesName_AreEscapedAtATerminalAlone(bool isTerminal, string expected)
    {
        using EzaFixture fixture = new() { OutputIsTerminal = isTerminal };
        fixture.ExtendedAttributes[fixture.PathOf("a.txt")] = [new ExtendedAttribute("user." + Raw, ReadOnlyMemory<byte>.Empty)];

        (_, string output, _) = fixture.Run("-T", "-@", "--color=never", fixture.PathOf("a.txt"));

        StringAssert.Contains(output, expected, StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, " [s" + Shown + " (t" + Shown + ")]")]
    [DataRow(false, " [s" + Raw + " (t" + Raw + ")]")]
    public void Run_ControlsInAMountsSourceAndType_AreEscapedAtATerminalAlone(bool isTerminal, string expected)
    {
        using EzaFixture fixture = new() { OutputIsTerminal = isTerminal };
        fixture.MountPoints.Add(new MountPoint(fixture.RealPathOf("empty"), "s" + Raw, "t" + Raw));

        (_, string output, _) = fixture.Run("-T", "-M", "--color=never", "-L", "1", fixture.Root);

        StringAssert.Contains(output, expected, StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, "e\\u{a}" + Shown)]
    [DataRow(false, "e\n" + Raw)]
    public void Run_ADeniedDirectoryWithControlsInItsPath_ShowsThemAsTextWhereStandardErrorIsATerminal(bool isTerminal, string shown)
    {
        using EzaFixture fixture = new() { ErrorIsTerminal = isTerminal, OutputIsTerminal = !isTerminal };
        string path = fixture.PathOf("e\n" + Raw);
        fixture.Metadata[path] = new EntryMetadata(EntryKind.Directory, 0);
        fixture.FailingDirectories[path] = new UnauthorizedAccessException();

        (_, _, string error) = fixture.Run("-1", path);

        string printed = fixture.Root + Path.DirectorySeparatorChar + shown.Replace("\\u{a}", "\\n", StringComparison.Ordinal);
        Assert.AreEqual($"Permission denied: {printed} - code: 13\n\nNo permission to list these (1):\n  {printed}\n", error);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_AFileThatCannotBeRead_QuotesItsControlsOnEveryStandardError(bool isTerminal)
    {
        using EzaFixture fixture = new() { ErrorIsTerminal = isTerminal };
        string path = fixture.PathOf("e" + Raw);
        fixture.FailingReads[path] = new FileNotFoundException();

        (_, _, string error) = fixture.Run("-1", path);

        StringAssert.Contains(error, "e" + Shown + "\": ", StringComparison.Ordinal);
        Assert.DoesNotContain("\u001b", error);
        Assert.DoesNotContain("\u009b", error);
    }

    [TestMethod]
    [DataRow(true, "--" + Shown)]
    [DataRow(false, "--" + Raw)]
    public void Run_AnUnknownArgumentWithControls_ShowsThemAsTextWhereStandardErrorIsATerminal(bool isTerminal, string expected)
    {
        using EzaFixture fixture = new() { ErrorIsTerminal = isTerminal };

        (_, _, string error) = fixture.Run("--" + Raw);

        StringAssert.Contains(error, expected, StringComparison.Ordinal);
        Assert.Contains("\n", error);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_ARefusedVariableWithControls_QuotesThemOnEveryStandardError(bool isTerminal)
    {
        using EzaFixture fixture = new() { ErrorIsTerminal = isTerminal };
        fixture.Environment["COLUMNS"] = Raw;

        (_, _, string error) = fixture.Run(fixture.Root);

        StringAssert.Contains(error, "\"" + Shown + "\"", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, "b\\u{9b}")]
    [DataRow(false, "b\u009b")]
    public void Branch_C1InABranchName_IsEscapedAtATerminalAlone(bool isTerminal, string expected)
    {
        GitRepositorySummary summary = GitRepositorySummary.NotRepository with { BranchKind = GitRepositoryBranchKind.Other, BranchName = "b\u009b" };

        string cell = new EzaGitCells(null, isTerminal).Branch(summary).Text;

        Assert.AreEqual(expected, cell);
    }
}
