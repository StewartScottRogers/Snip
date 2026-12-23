using Snip.Eza.Metadata;
using Snip.Eza.Render.Long;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Pins <see cref="LongColumnSelection"/> to the columns eza 0.23.5 printed for each option.</summary>
[TestClass]
public sealed class LongColumnSelectionTests
{
    private static readonly LongColumnChoice Everything = new()
    {
        Inode = true,
        Octal = true,
        Links = true,
        Language = true,
        CodeLines = true,
        CodePercent = true,
        Blocks = true,
        Group = true,
        Flags = true,
        SecurityContext = true,
        Times = [TimeField.Accessed, TimeField.Created, TimeField.Changed, TimeField.Modified],
        Git = true,
        GitRepo = true,
    };

    [TestMethod]
    public void Select_PlainLongOnUnix_IsPermissionsSizeUserAndModified()
    {
        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(new LongColumnChoice(), windows: false);

        CollectionAssert.AreEqual(new[] { LongColumn.Permissions, LongColumn.Size, LongColumn.User, LongColumn.Modified }, columns.ToArray());
    }

    [TestMethod]
    public void Select_PlainLongOnWindows_HasNoUserColumn()
    {
        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(new LongColumnChoice(), windows: true);

        CollectionAssert.AreEqual(new[] { LongColumn.Permissions, LongColumn.Size, LongColumn.Modified }, columns.ToArray());
    }

    [TestMethod]
    public void Select_EveryColumnOnUnix_FollowsEzasOrder()
    {
        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(Everything, windows: false);

        CollectionAssert.AreEqual(Enum.GetValues<LongColumn>(), columns.ToArray());
    }

    [TestMethod]
    public void Select_EveryColumnOnWindows_LeavesOutTheUnixOnlyColumns()
    {
        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(Everything, windows: true);

        CollectionAssert.AreEqual(
            new[] { LongColumn.Permissions, LongColumn.Size, LongColumn.Language, LongColumn.CodeLines, LongColumn.CodePercent, LongColumn.Flags, LongColumn.Modified, LongColumn.Changed, LongColumn.Created, LongColumn.Accessed, LongColumn.Git, LongColumn.GitRepo },
            columns.ToArray());
    }

    [TestMethod]
    public void Select_EveryNoOption_LeavesNoColumn()
    {
        LongColumnChoice choice = new() { Permissions = false, Size = false, User = false, Times = [] };

        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(choice, windows: false);

        Assert.AreEqual(0, columns.Count);
    }

    [TestMethod]
    public void Select_AccessedOnly_ReplacesTheModifiedDate()
    {
        IReadOnlyList<LongColumn> columns = LongColumnSelection.Select(new LongColumnChoice { Times = [TimeField.Accessed] }, windows: true);

        CollectionAssert.AreEqual(new[] { LongColumn.Permissions, LongColumn.Size, LongColumn.Accessed }, columns.ToArray());
    }

    [TestMethod]
    public void Select_NullChoice_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LongColumnSelection.Select(null!, windows: false));
    }
}
