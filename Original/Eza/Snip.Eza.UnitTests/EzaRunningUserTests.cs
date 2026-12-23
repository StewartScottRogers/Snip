using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza;

/// <summary>
/// Pins the colours of the user and group cells to eza 0.23.5, measured on Linux as root and as an ordinary user: the running
/// user is <c>uu</c> and their groups <c>gu</c>, root <c>uR</c> and <c>gR</c> to anybody else, and the rest <c>un</c> and <c>gn</c>.
/// </summary>
[TestClass]
public sealed class EzaRunningUserTests
{
    private const string Escape = "\u001b";
    private static readonly string[] Owners = ["-lg", "--no-permissions", "--no-filesize", "--no-time", "--color=always"];

    [TestMethod]
    [DataRow(1200L, new[] { 1200L, 1500L }, "[31mroot|[32mroot", "[35mbob|[36mdevs", "[33mal|[34mother")]
    [DataRow(0L, new[] { 0L }, "[35mroot|[36mroot", "[33mbob|[34mdevs", "[33mal|[34mother")]
    [DataRow(7777L, new long[0], "[31mroot|[32mroot", "[33mbob|[34mdevs", "[33mal|[34mother")]
    public void Run_LongWithOwners_PaintsTheRunningUserAndTheirGroupsApart(long user, long[] groups, string root, string bob, string al)
    {
        using EzaFixture fixture = OwnedFixture();
        fixture.RunningUser = new RunningUser(user, groups);
        fixture.Environment["EZA_COLORS"] = "uu=35:gu=36:uR=31:gR=32:un=33:gn=34";

        (_, string output, _) = fixture.Run([.. Owners, fixture.PathOf("src")]);
        string[] lines = output.Split('\n');

        AssertOwners(root, lines[0]);
        AssertOwners(al, lines[1]);
        fixture.Metadata[fixture.PathOf("src", "sub")] = Owned(1200, "bob", 1500, "devs");
        (_, output, _) = fixture.Run([.. Owners, fixture.PathOf("src")]);
        AssertOwners(bob, output.Split('\n')[1]);
    }

    [TestMethod]
    public void Run_LongWithDefaultColours_PaintsOnlyTheRunningUsersCells()
    {
        using EzaFixture fixture = OwnedFixture();
        fixture.RunningUser = new RunningUser(0, [0]);

        (_, string output, _) = fixture.Run([.. Owners, "-n", fixture.PathOf("src")]);

        Assert.AreEqual($"{Escape}[1;33m0{Escape}[0m    {Escape}[1;33m0{Escape}[0m    {Escape}[1;33mmain.rs{Escape}[0m\n1300 1600 {Escape}[1;34msub{Escape}[0m\n", output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_RealOwnerOffWindows_IsPaintedAsTheRunningUserAndGroup()
    {
        using EzaFixture fixture = new() { RunningUser = SystemRunningUser.Read() };
        fixture.Environment["EZA_COLORS"] = "uu=35:gu=36";
        string path = fixture.PathOf("src", "main.rs");
        EntryMetadata own = new SystemEntryMetadataReader().Read(path);
        fixture.Metadata[path] = own with { GroupId = fixture.RunningUser.GroupIds.First(), GroupName = "mine" };

        (_, string output, _) = fixture.Run([.. Owners, "-f", fixture.PathOf("src")]);

        Assert.StartsWith($"{Escape}[35m{own.UserName}{Escape}[0m {Escape}[36mmine{Escape}[0m ", output);
    }

    private static void AssertOwners(string expected, string line)
    {
        string[] cells = expected.Split('|');
        StringAssert.Contains(line, $"{Escape}{cells[0]}{Escape}[0m ");
        StringAssert.Contains(line, $"{Escape}{cells[1]}{Escape}[0m ");
    }

    // src/main.rs is root's, and src/sub is another user's, of a group nobody here is in.
    private static EzaFixture OwnedFixture()
    {
        EzaFixture fixture = new() { Windows = false };
        fixture.Metadata[fixture.PathOf("src", "main.rs")] = Owned(0, "root", 0, "root") with { Kind = EntryKind.File };
        fixture.Metadata[fixture.PathOf("src", "sub")] = Owned(1300, "al", 1600, "other");
        return fixture;
    }

    private static EntryMetadata Owned(long user, string userName, long group, string groupName) =>
        new(EntryKind.Directory, 0) { UserId = user, UserName = userName, GroupId = group, GroupName = groupName };
}
