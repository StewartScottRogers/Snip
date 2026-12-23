using System.Runtime.InteropServices;
using Snip.Eza.Metadata;

namespace Snip.Eza;

/// <summary>
/// Pins what <c>snip list</c> prints, and on which stream, for directories and entries that cannot be read, to what eza 0.23.5
/// was measured to print on Linux and on Windows (ADR-0225), but for the closing block's heading, which is Snip's own (ADR-0275). The fixture's <see cref="EzaFixture.Windows"/> picks the
/// platform's rules; the operating system's message is the running platform's.
/// </summary>
[TestClass]
public sealed class EzaUnreadableDirectoryTests
{
    private const string Escape = "\u001b";
    private static readonly string Denied13 = $"<{Marshal.GetPInvokeErrorMessage(13)} (os error 13)>";

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_OneLineOverADeniedDirectory_ReportsItOnStandardErrorAndSucceeds(bool windows)
    {
        using EzaFixture fixture = new() { Windows = windows };
        fixture.FailingDirectories[fixture.Root] = Denied();

        (int exitCode, string output, string error) = fixture.Run("-1", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"Permission denied: {fixture.Root} - code: 13\n\nNo permission to list these (1):\n  {fixture.Root}\n", error);
    }

    [TestMethod]
    public void Run_SeveralArgumentsDenied_ClosesWithOneBlockAndHeadsTheOthersWithoutABlankLine()
    {
        using EzaFixture fixture = new();
        string empty = fixture.PathOf("empty");
        string sub = fixture.PathOf("src", "sub");
        fixture.FailingDirectories[empty] = Denied();
        fixture.FailingDirectories[sub] = Denied();

        (int exitCode, string output, string error) = fixture.Run("-1", "--no-quotes", empty, fixture.PathOf("src"), sub);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"{fixture.PathOf("src")}:\nmain.rs\nsub\n", output);
        Assert.AreEqual(
            $"Permission denied: {empty} - code: 13\nPermission denied: {sub} - code: 13\n\n"
            + $"No permission to list these (2):\n  {empty}\n  {sub}\n",
            error);
    }

    [TestMethod]
    public void Run_RecurseOverDeniedDirectories_ClosesEachLevelWithItsOwnBlock()
    {
        using EzaFixture fixture = new();
        string empty = fixture.PathOf("empty");
        string sub = fixture.PathOf("src", "sub");
        string zoo = fixture.PathOf("zoo");
        Directory.CreateDirectory(zoo);
        fixture.FailingDirectories[empty] = Denied();
        fixture.FailingDirectories[sub] = Denied();
        fixture.FailingDirectories[zoo] = Denied();

        (int exitCode, string output, string error) = fixture.Run("-1R", "--no-quotes", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"a.txt\nbig.bin\nempty\nsrc\nzoo\n\n{fixture.PathOf("src")}:\nmain.rs\nsub\n", output);
        Assert.AreEqual(
            $"Permission denied: {empty} - code: 13\nPermission denied: {sub} - code: 13\n\n"
            + $"No permission to list these (1):\n  {sub}\nPermission denied: {zoo} - code: 13\n\n"
            + $"No permission to list these (2):\n  {empty}\n  {zoo}\n",
            error);
    }

    [TestMethod]
    public void Run_RecurseOverADirectoryRemovedSince_ReportsOneLineAndSucceeds()
    {
        using EzaFixture fixture = new() { Windows = false };
        string empty = fixture.PathOf("empty");
        fixture.FailingDirectories[empty] = new DirectoryNotFoundException();

        (int exitCode, string output, string error) = fixture.Run("-1R", "--no-quotes", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            $"a.txt\nbig.bin\nempty\nsrc\n\n{fixture.PathOf("src")}:\nmain.rs\nsub\n\n{fixture.PathOf("src", "sub")}:\nlib.rs\n",
            output);
        Assert.AreEqual($"{empty}: {Marshal.GetPInvokeErrorMessage(2)} (os error 2)\n", error);
    }

    [TestMethod]
    public void Run_TreeOverADeniedDirectory_DrawsTheReasonAsItsOnlyChild()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.FailingDirectories[fixture.PathOf("empty")] = Denied();
        fixture.FailingDirectories[fixture.PathOf("src", "sub")] = new IOException("input/output error", 5);

        (int exitCode, string output, string error) = fixture.Run("-T", "--no-quotes", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            $"{fixture.Root}\n├── a.txt\n├── big.bin\n├── empty\n│   └── {Denied13}\n└── src\n    ├── main.rs\n    └── sub\n"
            + $"        └── <{Marshal.GetPInvokeErrorMessage(5)} (os error 5)>\n",
            output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_TreeOnWindows_DrawsTheWin32Error()
    {
        using EzaFixture fixture = new() { Windows = true };
        fixture.FailingDirectories[fixture.Root] = Denied();

        (int exitCode, string output, _) = fixture.Run("-T", "--no-quotes", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"└── <{Marshal.GetPInvokeErrorMessage(5)} (os error 5)>", output.Split('\n')[1]);
    }

    [TestMethod]
    public void Run_TreeInColour_PaintsTheReasonAsABrokenLink()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.FailingDirectories[fixture.PathOf("empty")] = Denied();

        (_, string output, _) = fixture.Run("-T", "-D", "-L2", "--color=always", fixture.Root);

        StringAssert.Contains(output, $"{Escape}[1;90m│   └── {Escape}[0m{Escape}[31m{Denied13}{Escape}[0m\n");
    }

    [TestMethod]
    public void Run_LongTreeWithAttributes_DrawsTheReasonBelowThem()
    {
        using EzaFixture fixture = new() { Windows = false };
        string empty = fixture.PathOf("empty");
        fixture.ExtendedAttributes[empty] = [new ExtendedAttribute("user.t", "hi"u8.ToArray())];
        fixture.FailingDirectories[empty] = Denied();

        (_, string output, _) = fixture.Run("-lT@", "--no-quotes", "--no-permissions", "--no-user", "--no-time", empty);

        Assert.AreEqual($"- {empty}\n  ├── user.t: \"hi\"\n  └── {Denied13}\n", output);
    }

    [TestMethod]
    public void Run_EntryThatCannotBeReadOffWindows_IsListedAsRootsEmptyOne()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.FailingReads[fixture.PathOf("src", "main.rs")] = Denied();
        fixture.FailingReads[fixture.PathOf("src", "sub")] = new FileNotFoundException();

        (int exitCode, string output, string error) = fixture.Run("-liHSg", fixture.PathOf("src"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("0 .--------- 0 0 0 root root - main.rs\n0 d--------- 0 - - root root - sub\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_EntryThatCannotBeReadOnWindows_IsListedEmptyAndWithoutADate()
    {
        using EzaFixture fixture = new() { Windows = true };
        fixture.FailingReads[fixture.PathOf("src", "main.rs")] = new FileNotFoundException();

        (int exitCode, string output, string error) = fixture.Run("-lf", "--no-permissions", fixture.PathOf("src"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("0 - main.rs\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_DotEntriesThatCannotBeRead_AreListedAllTheSame()
    {
        using EzaFixture fixture = new();
        string src = fixture.PathOf("src");
        fixture.FailingReads[Path.Join(src, "..")] = Denied();

        (int exitCode, string output, _) = fixture.Run("-1aa", src);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(".\n..\nmain.rs\nsub\n", output);
    }

    // As .NET throws it on Linux: the errno is its cause's.
    private static UnauthorizedAccessException Denied() => new("denied", new IOException("Permission denied", 13));
}
